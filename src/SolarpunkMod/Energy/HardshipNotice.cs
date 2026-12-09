using System.Reflection;
using Game.SceneFlow;
using Game.UI.Localization;
using Game.UI.Menu;
using Unity.Entities;

namespace SolarpunkMod.Energy
{
    /// <summary>
    /// Tells the player a hard time or a storm starts, in the game's notification corner (top left), where mod
    /// downloads show. Not a chirp: chirps are saved entities, and this must leave nothing in the save.
    /// Called through reflection: the methods' optional progress parameter is a type from an assembly
    /// the mod does not reference.
    /// </summary>
    internal static class HardshipNotice
    {
        private const string HardshipIdentifier = "SolarpunkHardship";
        private const float ShownSeconds = 20f;

        private static readonly MethodInfo AddMethod = typeof(NotificationUISystem).GetMethod(nameof(NotificationUISystem.AddOrUpdateNotification));
        private static readonly MethodInfo RemoveMethod = typeof(NotificationUISystem).GetMethod(nameof(NotificationUISystem.RemoveNotification));

        public static void Show(World world, string english, string french) =>
            Show(world, HardshipIdentifier, "Hard times", "Coup dur", english, french);

        /// <summary>One notice per identifier: a new one with the same identifier replaces it.</summary>
        public static void Show(World world, string identifier, string englishTitle, string frenchTitle, string english, string french)
        {
            var notifications = world.GetExistingSystemManaged<NotificationUISystem>();
            if (notifications == null || AddMethod == null || RemoveMethod == null)
                return;
            var isFrench = GameManager.instance.localizationManager.activeLocaleId.StartsWith("fr");
            LocalizedString? title = LocalizedString.Value(isFrench ? frenchTitle : englishTitle);
            LocalizedString? text = LocalizedString.Value(isFrench ? french : english);
            AddMethod.Invoke(notifications, new object[] { identifier, title, text, null, null, null, null });
            RemoveMethod.Invoke(notifications, new object[] { identifier, ShownSeconds, title, text, null, null, null, null });
        }
    }
}
