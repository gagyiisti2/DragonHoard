using DragonHoard.Rendering.Cameras;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Rendering
{
    public class CameraMathTests
    {
        private const float Epsilon = 1e-5f;

        [Fact]
        public void AspectRatio_UsesWidthOverHeight()
        {
            float aspect = CameraMath.AspectRatio(new Vector2D<int>(1280, 720));

            Assert.InRange(aspect, 16f / 9f - Epsilon, 16f / 9f + Epsilon);
        }

        [Fact]
        public void AspectRatio_ZeroHeight_ReturnsOne()
        {
            // minimalizalt ablaknal a framebuffer magassaga 0 - nem szabad nullaval osztani
            Assert.Equal(1f, CameraMath.AspectRatio(new Vector2D<int>(800, 0)));
        }

        [Fact]
        public void WithoutTranslation_RemovesOnlyTranslation()
        {
            Matrix4X4<float> view = Matrix4X4.CreateLookAt(new Vector3D<float>(3f, 4f, 5f), Vector3D<float>.Zero, Vector3D<float>.UnitY);

            Matrix4X4<float> result = CameraMath.WithoutTranslation(view);

            // sorvektoros konvencio: az eltolas az utolso sorban (M41, M42, M43) van
            Assert.Equal(0f, result.M41);
            Assert.Equal(0f, result.M42);
            Assert.Equal(0f, result.M43);

            // minden mas (a forgatas es M44) valtozatlan
            float[] expected = [view.M11, view.M12, view.M13, view.M14, view.M21, view.M22, view.M23, view.M24,
                                view.M31, view.M32, view.M33, view.M34, view.M44];
            float[] actual = [result.M11, result.M12, result.M13, result.M14, result.M21, result.M22, result.M23, result.M24,
                              result.M31, result.M32, result.M33, result.M34, result.M44];
            Assert.Equal(expected, actual);
        }
    }
}
