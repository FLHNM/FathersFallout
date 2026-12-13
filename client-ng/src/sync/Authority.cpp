// FathersFallout - online co-op for Fallout 4
// Copyright (C) 2026 FatherLamb. Licensed under the GNU GPL v3 with additional terms: see LICENSE
// and NOTICE ("FathersFallout" and "FatherLamb" are reserved names; modified versions must be renamed).

#include "pch.h"
#include "sync/Authority.h"
#include "sync/DynamicActors.h"
#include "sync/CoopSync.h"
#include "sync/Range.h"
#include "sync/WorldPause.h"
#include "network/NetworkClient.h"

#include <atomic>
#include <chrono>
#include <unordered_map>
#include <vector>

namespace F4MP::Authority
{
    namespace
    {
        // paused: that game is stopped in a menu (Pip-Boy, a container, VATS, Esc): it can't run NPCs, so the areas it
        // owned go to the next player who has them loaded until it has been back a moment (Update 26: the world went
        // still on the other screen whenever someone opened their Pip-Boy).
        struct PlayerArea { uint32_t id; uint32_t space; RE::NiPoint3 pos; float radius; bool paused = false; };
        std::unordered_map<uint32_t, std::chrono::steady_clock::time_point> g_pausedUntil;   // player -> paused till
        constexpr auto kResumeGrace = std::chrono::milliseconds(2000);   // its game catches up as a mirror first

        std::vector<PlayerArea> g_players;                    // refreshed every tick, includes us
        std::unordered_map<uint32_t, float> g_radius;          // remote loaded radius (from hello)
        std::atomic<uint32_t> g_localSpace{ 0 };
        uint32_t g_hostId = 0;

        // Prefer the interior of a loaded area over a cell still loading at its edge.
        constexpr float kClaimFraction = 0.85f;

        float Dist2(const RE::NiPoint3& a, const RE::NiPoint3& b)
        {
            const float dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
            return dx * dx + dy * dy + dz * dz;
        }

        const PlayerArea* Find(uint32_t id)
        {
            for (auto& p : g_players)
                if (p.id == id) return &p;
            return nullptr;
        }

        bool Covers(const PlayerArea& p, uint32_t space, const RE::NiPoint3& pos, float fraction)
        {
            if (p.paused) return false;
            // Space 0 = unknown (e.g. the test simulator): assume the same space.
            if (p.space && space && p.space != space) return false;
            const float r = p.radius * fraction;
            return Dist2(p.pos, pos) <= r * r;
        }
    }

    uint32_t SpaceOf(const RE::TESObjectREFR* ref)
    {
        auto* cell = ref ? ref->GetParentCell() : nullptr;
        if (!cell) return 0;
        if (cell->IsInterior()) return cell->GetFormID();
        return cell->worldSpace ? cell->worldSpace->GetFormID() : 0;
    }

    uint32_t LocalSpace()
    {
        const uint32_t s = SpaceOf(RE::PlayerCharacter::GetSingleton());
        g_localSpace = s;
        return s;
    }

    uint32_t LocalSpaceAtomic() { return g_localSpace; }

    void SetRemoteRadius(uint32_t playerId, float radius) { if (radius > 0.0f) g_radius[playerId] = radius; }
    void SetHost(uint32_t playerId) { g_hostId = playerId; }
    uint32_t HostId() { return IsHost() ? MyId() : g_hostId; }
    uint32_t MyId() { return Network::NetworkClient::GetInstance().GetPlayerId(); }
    bool HostAreaKnown() { return IsHost() || Find(HostId()) != nullptr; }

    void Refresh()
    {
        g_players.clear();
        const auto now = std::chrono::steady_clock::now();
        auto paused = [&](uint32_t id, bool flag) {
            if (flag) g_pausedUntil[id] = now + kResumeGrace;
            auto it = g_pausedUntil.find(id);
            return it != g_pausedUntil.end() && now < it->second;
        };
        auto* pl = RE::PlayerCharacter::GetSingleton();
        if (pl) g_players.push_back({ MyId(), LocalSpace(), pl->GetPosition(), Range::Loaded(), paused(MyId(), WorldPause::LocalPaused()) });
        for (auto& [id, m] : Network::NetworkClient::GetInstance().GetRemotePlayers()) {
            auto r = g_radius.find(id);
            g_players.push_back({ id, m.cellId, { m.x, m.y, m.z }, r != g_radius.end() ? r->second : 2.0f * Range::kCellSize,
                paused(id, (m.extraFlags & Network::kPosPaused) != 0) });
        }
    }

    bool IsPaused(uint32_t playerId)
    {
        const auto* p = Find(playerId);
        return p && p->paused;
    }

    uint32_t OwnerOf(uint32_t space, const RE::NiPoint3& pos)
    {
        // Local ownership history can differ after a pause or teleport. Rank only
        // current candidates, using the same tie-break even on the outer ring.
        const auto* host = Find(HostId());
        for (float fraction : { kClaimFraction, 1.0f }) {
            if (host && Covers(*host, space, pos, fraction)) return host->id;
            uint32_t best = 0;
            for (const auto& p : g_players)
                if (Covers(p, space, pos, fraction) && (!best || p.id < best)) best = p.id;
            if (best) return best;
        }
        return 0;
    }

    bool IOwn(const RE::TESObjectREFR* ref)
    {
        if (!ref) return false;
        // : the guest's random encounter was copied to the host, the host's copy ran its own
        // AI in the host's area (and was echoed back as the host's), while the guest's original stood
        // elsewhere: the host watched raiders shoot the guest, who saw nobody.
        if (const uint32_t fid = ref->GetFormID(); fid >= DynamicActors::kRuntimeIdStart) {
            if (DynamicActors::IsMirrorCopy(fid)) return false;
            if (DynamicActors::IsOurAnnounced(fid)) return true;
        }
        // Our companion follows us into areas another game runs: still ours (the others show a copy).
        if (DynamicActors::IsOurCompanion(ref->As<RE::Actor>())) return true;
        return IOwnArea(ref);
    }

    bool IOwnArea(const RE::TESObjectREFR* ref)
    {
        if (!ref) return false;
        const uint32_t space = SpaceOf(ref);
        const auto pos = ref->GetPosition();
        const auto owner = OwnerOf(space, pos);
        return !owner || owner == MyId();  // preserve local fallback outside known coverage
    }

    void Reset()
    {
        g_players.clear();
        g_radius.clear();
        g_pausedUntil.clear();
        g_hostId = 0;
    }
}
