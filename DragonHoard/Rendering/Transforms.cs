using Silk.NET.Maths;

namespace DragonHoard.Rendering
{
    internal static class Transforms
    {
        /// <summary>
        /// A normalok transzformacioja: a modellmatrix eltolas nelkuli reszenek inverz-transzponaltja.
        /// Igy a normal nem egyenletes skalazas utan is meroleges marad a feluletre.
        /// </summary>
        public static Matrix3X3<float> NormalMatrix(Matrix4X4<float> model)
        {
            Matrix4X4<float> linear = model;

            // az eltolas (sorvektorosan az utolso sor) es a vetitesi resz kinullazasa
            linear.M41 = 0f;
            linear.M42 = 0f;
            linear.M43 = 0f;
            linear.M14 = 0f;
            linear.M24 = 0f;
            linear.M34 = 0f;
            linear.M44 = 1f;

            // nem invertalhato (pl. 0-ra skalazott) modellnel nincs ertelmes normal: maradjon az egyseg
            if (!Matrix4X4.Invert(linear, out Matrix4X4<float> inverse))
                return Matrix3X3<float>.Identity;

            return new Matrix3X3<float>(Matrix4X4.Transpose(inverse));
        }
    }
}
