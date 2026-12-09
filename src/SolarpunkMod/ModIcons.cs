namespace SolarpunkMod
{
    /// <summary>
    /// Our own menu icons, drawn with the local image generator and shipped by the UI build
    /// (UI/src/images/icons): the game serves every UI mod's folder under coui://ui-mods/.
    /// </summary>
    internal static class ModIcons
    {
        public static string Path(string name) => $"coui://ui-mods/images/{name}.png";
    }
}
