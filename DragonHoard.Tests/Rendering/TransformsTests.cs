using DragonHoard.Rendering;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Rendering
{
    public class TransformsTests
    {
        private const float Epsilon = 1e-5f;

        [Fact]
        public void NormalMatrix_OfPureRotation_EqualsRotation()
        {
            Matrix4X4<float> rotation = Matrix4X4.CreateRotationY(0.7f);

            Matrix3X3<float> normalMatrix = Transforms.NormalMatrix(rotation);

            // forgatasnal az inverz-transzponalt maga a forgatas
            AssertMatrixEqual(new Matrix3X3<float>(rotation), normalMatrix);
        }

        [Fact]
        public void NormalMatrix_IgnoresTranslation()
        {
            Matrix4X4<float> translation = Matrix4X4.CreateTranslation(5f, -3f, 2f);

            Matrix3X3<float> normalMatrix = Transforms.NormalMatrix(translation);

            // a normal irany, az eltolas nem hat ra
            AssertMatrixEqual(Matrix3X3<float>.Identity, normalMatrix);
        }

        [Fact]
        public void NormalMatrix_KeepsNormalsPerpendicularUnderNonUniformScale()
        {
            // x iranyban 2-szeres nyujtas: egy 45 fokos felulet laposabb lesz
            Matrix4X4<float> model = Matrix4X4.CreateScale(new Vector3D<float>(2f, 1f, 1f));
            var tangent = new Vector3D<float>(1f, -1f, 0f); // a feluleten fekvo irany
            var normal = new Vector3D<float>(1f, 1f, 0f);   // ra meroleges normal

            Vector3D<float> transformedTangent = Multiply(tangent, new Matrix3X3<float>(model));
            Vector3D<float> transformedNormal = Multiply(normal, Transforms.NormalMatrix(model));

            // a normalnak a transzformacio utan is merolegesnek kell maradnia a feluletre
            Assert.InRange(Vector3D.Dot(transformedTangent, transformedNormal), -Epsilon, Epsilon);
        }

        // sorvektoros szorzas: v * M
        private static Vector3D<float> Multiply(Vector3D<float> v, Matrix3X3<float> m)
        {
            return new Vector3D<float>(
                v.X * m.M11 + v.Y * m.M21 + v.Z * m.M31,
                v.X * m.M12 + v.Y * m.M22 + v.Z * m.M32,
                v.X * m.M13 + v.Y * m.M23 + v.Z * m.M33);
        }

        private static void AssertMatrixEqual(Matrix3X3<float> expected, Matrix3X3<float> actual)
        {
            float[] e = [expected.M11, expected.M12, expected.M13, expected.M21, expected.M22, expected.M23, expected.M31, expected.M32, expected.M33];
            float[] a = [actual.M11, actual.M12, actual.M13, actual.M21, actual.M22, actual.M23, actual.M31, actual.M32, actual.M33];

            for (int i = 0; i < e.Length; i++)
            {
                Assert.InRange(a[i], e[i] - Epsilon, e[i] + Epsilon);
            }
        }
    }
}
