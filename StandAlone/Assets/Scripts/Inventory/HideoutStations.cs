using System;
using System.Collections.Generic;

namespace Nightfall
{
    public enum StationUse { Storage, Refrigeration, Modification, Assembly, Salvage }

    public sealed class HideoutStation
    {
        public StationUse Use { get; }
        public IReadOnlyList<RecipeIngredient> InstallationCost { get; }
        public const float InstallSeconds = 3f;

        HideoutStation(StationUse use, params RecipeIngredient[] cost)
        {
            Use = use;
            InstallationCost = Array.AsReadOnly(cost);
        }

        static readonly Dictionary<string, HideoutStation> definitions = new Dictionary<string, HideoutStation>
        {
            ["Shelving"] = new HideoutStation(StationUse.Storage),
            ["Freezer"] = new HideoutStation(StationUse.Refrigeration,
                new RecipeIngredient("cable", 1), new RecipeIngredient("bearing", 1)),
            ["WeaponBench"] = new HideoutStation(StationUse.Modification, new RecipeIngredient("wrench", 1)),
            ["AssemblyBench"] = new HideoutStation(StationUse.Assembly, new RecipeIngredient("driver", 1)),
            ["SalvageBench"] = new HideoutStation(StationUse.Salvage, new RecipeIngredient("hex_nut", 1))
        };

        public static HideoutStation Find(string facilityId) =>
            facilityId != null && definitions.TryGetValue(facilityId, out var station) ? station : null;
    }

    // Each key denotes one fixed facility in the hideout. Deadlines survive scene unloads.
    internal static class HideoutInstallations
    {
        static Dictionary<string, long> Orders => InventorySession.Current.InstallationFinishUtc;
        public static bool HasOrder(string id) => Orders.ContainsKey(id);
        public static float Remaining(string id) => Orders.TryGetValue(id, out var finish)
            ? (float)Math.Max(0, (new DateTime(finish, DateTimeKind.Utc) - DateTime.UtcNow).TotalSeconds) : 0;

        public static bool TryBegin(string id, HideoutStation station)
        {
            if (station == null || Orders.ContainsKey(id) || station.InstallationCost.Count == 0) return false;
            if (!FacilityRecipes.TryConsume(station.InstallationCost)) return false;
            Orders.Add(id, DateTime.UtcNow.AddSeconds(HideoutStation.InstallSeconds).Ticks);
            return true;
        }
    }
}
