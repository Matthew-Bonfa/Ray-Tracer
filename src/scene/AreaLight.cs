using System;
using System.Threading;

namespace RayTracer
{
    /// <summary>
    /// Area light that supports soft shadows with an emissive material.
    /// The area light is strictly rectangular shaped.
    /// </summary>
    public class AreaLight
    {
        public Vector3 Position { get; private set; }
        public Vector3 width { get; private set; }
        public Vector3 height { get; private set; }
        public EmissiveMaterial material;

        // Thread safe randon number generator
        private static readonly ThreadLocal<Random> rng = new ThreadLocal<Random>(() => new Random(Guid.NewGuid().GetHashCode()));


        public AreaLight(Vector3 position, Vector3 width, Vector3 height, Color color, double intensity = 1.0)
        {
            Position = position;
            this.width = width;
            this.height = height;
            material = new EmissiveMaterial(color, intensity);
        }

        
        /// <summary>
        /// Samples a random point on the area light surface.
        /// </summary>
        public Vector3 SamplePoint()
        {
            double ru = rng.Value.NextDouble();
            double rv = rng.Value.NextDouble();
            return Position + ru * width + rv * height;
        }

        /// <summary>
        /// Color of emissive area light.
        /// </summary>
        /// <returns>Color of emission</returns>
        public Color Emission() { return material.GetEmission(); }

        /// <summary>
        /// Material of the area light.
        /// </summary>
        public EmissiveMaterial Material() { return this.material; }
    }
}
