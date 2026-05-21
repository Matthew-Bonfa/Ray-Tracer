namespace RayTracer
{
    /// <summary>
    /// Represents a purely emissive material, used for area lights.
    /// This material emits light but does not reflect, transmit, or refract.
    /// </summary>
    public class EmissiveMaterial : Material
    {
        public Color EmissionColor { get; private set; }
        public double Intensity { get; private set; }

        public EmissiveMaterial(Color emissionColor, double intensity = 1.0)
            : base(
                ambientColor: new Color(0, 0, 0),
                diffuseColor: new Color(0, 0, 0),
                specularColor: new Color(0, 0, 0),
                shininess: 0,
                reflectivity: 0,
                transmissivity: 0,
                refractiveIndex: 1.0)
        {
            this.EmissionColor = emissionColor;
            this.Intensity = intensity;
        }

        /// <summary>
        /// Gets the emitted light color (scaled by intensity).
        /// </summary>
        public Color GetEmission()
        {
            return EmissionColor * Intensity;
        }
    }
}
