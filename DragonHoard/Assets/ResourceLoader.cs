using System.Reflection;

namespace DragonHoard.Assets
{
    /// <summary>
    /// Beagyazott eroforrasok (shaderek, kepek, modellek) betoltese relativ utvonal alapjan.
    /// Pl. "Shaders/lit.vert" -> "DragonHoard.Shaders.lit.vert" nevu beagyazott eroforras.
    /// </summary>
    internal sealed class ResourceLoader
    {
        private readonly Assembly assembly;
        private readonly string rootNamespace;

        public ResourceLoader(Assembly assembly, string rootNamespace)
        {
            this.assembly = assembly;
            this.rootNamespace = rootNamespace;
        }

        /// <summary>
        /// A jatek sajat eroforrasai (a DragonHoard projektbe agyazott fajlok).
        /// </summary>
        public static ResourceLoader ForGame { get; } = new ResourceLoader(typeof(ResourceLoader).Assembly, "DragonHoard");

        /// <summary>
        /// "Shaders/lit.vert" vagy "Shaders\lit.vert" -> "DragonHoard.Shaders.lit.vert"
        /// </summary>
        public string ToResourceName(string relativePath)
        {
            return rootNamespace + "." + relativePath.Replace('\\', '.').Replace('/', '.');
        }

        public Stream OpenStream(string relativePath)
        {
            string resourceName = ToResourceName(relativePath);

            Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                // ha elirtuk a nevet, kiirjuk az osszes letezot, igy azonnal latszik a hiba
                string available = string.Join(Environment.NewLine + "  ", assembly.GetManifestResourceNames().Order());
                throw new FileNotFoundException(
                    $"Embedded resource '{resourceName}' not found (requested path: '{relativePath}')."
                    + Environment.NewLine + "Available resources:" + Environment.NewLine + "  " + available,
                    resourceName);
            }

            return stream;
        }

        public string ReadText(string relativePath)
        {
            using Stream stream = OpenStream(relativePath);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
