namespace DragonHoard.Rendering.Cameras
{
    /// <summary>A valtogathato kameranezetek (C billentyu).</summary>
    internal enum CameraMode
    {
        ThirdPerson,
        FirstPerson,
    }

    internal static class CameraModeExtensions
    {
        /// <summary>A kovetkezo nezet, korbe (az utolso utan az elso jon).</summary>
        public static CameraMode Next(this CameraMode mode) => mode switch
        {
            CameraMode.ThirdPerson => CameraMode.FirstPerson,
            _ => CameraMode.ThirdPerson,
        };
    }
}
