using System;
using System.Collections.Generic;

namespace Nightfall
{
    public sealed class SceneCatalog
    {
        public static readonly SceneCatalog MainMenu = new("MainMenu", "主菜单");
        public static readonly SceneCatalog Hideout = new("Hideout", "藏身处");
        public static readonly SceneCatalog TestMap = new("TestMap", "旧港码头");
        public static readonly SceneCatalog Range = new("ShootingRange", "靶场");

        // The first scene is the standalone player's entry point.
        public static IReadOnlyList<SceneCatalog> All { get; } =
            Array.AsReadOnly(new[] { MainMenu, Hideout, TestMap, Range });

        public string Id { get; }
        public string DisplayName { get; }
        public string AssetPath => "Assets/Scenes/" + Id + ".unity";

        private SceneCatalog(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public static SceneCatalog Find(string id)
        {
            foreach (var scene in All)
                if (scene.Id == id) return scene;
            return null;
        }
    }
}
