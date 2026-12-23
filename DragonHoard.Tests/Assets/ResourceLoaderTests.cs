using DragonHoard.Assets;

namespace DragonHoard.Tests.Assets
{
    public class ResourceLoaderTests
    {
        [Fact]
        public void ToResourceName_ConvertsSlashesToDots()
        {
            var loader = new ResourceLoader(typeof(ResourceLoaderTests).Assembly, "DragonHoard");

            Assert.Equal("DragonHoard.Shaders.lit.vert", loader.ToResourceName("Shaders/lit.vert"));
            Assert.Equal("DragonHoard.Resources.Skybox.sky.png", loader.ToResourceName(@"Resources\Skybox\sky.png"));
        }

        [Fact]
        public void ReadText_ReturnsEmbeddedContent()
        {
            var loader = new ResourceLoader(typeof(ResourceLoaderTests).Assembly, "DragonHoard.Tests");

            Assert.Equal("hello dragon", loader.ReadText("TestResources/hello.txt").Trim());
        }

        [Fact]
        public void OpenStream_MissingResource_ListsRequestedAndAvailableNames()
        {
            var loader = new ResourceLoader(typeof(ResourceLoaderTests).Assembly, "DragonHoard.Tests");

            var ex = Assert.Throws<FileNotFoundException>(() => loader.OpenStream("TestResources/nope.txt"));

            Assert.Contains("DragonHoard.Tests.TestResources.nope.txt", ex.Message);
            Assert.Contains("DragonHoard.Tests.TestResources.hello.txt", ex.Message);
        }
    }
}
