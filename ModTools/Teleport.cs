using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.Property;
using UnityEngine;

namespace ModTools
{
    /// <summary>Teleport the player to any owned property, including laundering businesses.</summary>
    public static class Teleport
    {
        public class Destination
        {
            public string Name;
            public bool IsBusiness;
            public Property Property;
        }

        /// <summary>Owned properties and owned businesses, deduplicated, sorted by name.</summary>
        public static List<Destination> OwnedDestinations()
        {
            var seen = new HashSet<IntPtr>();
            var list = new List<Destination>();

            void Add(Property p, bool business)
            {
                if (p == null || !seen.Add(p.Pointer)) return;
                string name;
                try { name = string.IsNullOrWhiteSpace(p.propertyName) ? p.gameObject.name : p.propertyName; }
                catch { name = "(unnamed)"; }
                list.Add(new Destination { Name = name, IsBusiness = business, Property = p });
            }

            var businesses = Business.OwnedBusinesses;
            for (int i = 0; businesses != null && i < businesses.Count; i++) Add(businesses[i], true);
            var props = Property.OwnedProperties;
            for (int i = 0; props != null && i < props.Count; i++)
            {
                var p = props[i];
                Add(p, p != null && p.TryCast<Business>() != null);
            }
            return list.OrderBy(d => d.IsBusiness).ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <returns>null on success, otherwise a message for the user.</returns>
        public static string To(Destination d)
        {
            if (d?.Property == null) return "That property no longer exists.";
            var player = Player.Local;
            if (player == null) return "No local player (load a save first).";
            if (player.IsInVehicle) return "Get out of the vehicle first.";

            var target = d.Property.SpawnPoint ?? d.Property.InteriorSpawnPoint ?? d.Property.transform;
            var movement = PlayerSingleton<PlayerMovement>.Instance;
            if (movement == null) return "Player movement isn't available right now.";

            Mod.Trace($"teleporting to {d.Name} at {target.position}");
            // The game's own teleport: moves the character controller properly. The spawn point marks the ground,
            // so place the player's feet on it.
            movement.Teleport(target.position, target.rotation, true);
            return null;
        }
    }
}
