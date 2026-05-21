using System;
using System.Numerics;

namespace RayTracer
{
    /// <summary>
    /// Class to represent an (infinite) plane in a scene.
    /// </summary>
    public class Plane : SceneEntity
    {
        private Vector3 center;
        private Vector3 normal;
        private Material material;

        /// <summary>
        /// Construct an infinite plane object.
        /// </summary>
        /// <param name="center">Position of the center of the plane</param>
        /// <param name="normal">Direction that the plane faces</param>
        /// <param name="material">Material assigned to the plane</param>
        public Plane(Vector3 center, Vector3 normal, Material material)
        {
            this.center = center;
            this.normal = normal.Normalized();
            this.material = material;
        }

        /// <summary>
        /// Determine if a ray intersects with the plane, and if so, return hit data.
        /// </summary>
        /// <param name="ray">Ray to check</param>
        /// <returns>Hit data (or null if no intersection)</returns>
        public RayHit Intersect(Ray ray)
        {
            double denominator = normal.Dot(ray.Direction);

            // Parallel check using a slightly larger epsilon for planes to avoid
            // numerical inconsistencies at shallow angles.
            if (Math.Abs(denominator) < Scene.EPSILON * 10)
            {
                return null;
            }

            // Finds the intersection time
            Vector3 centerToOrigin = center - ray.Origin;
            double t = normal.Dot(centerToOrigin) / denominator;

            // Behind origin check
            if (t < Scene.EPSILON)
            {
                return null;
            }

            // Calculates the intersection point
            Vector3 intersection = ray.Origin + ray.Direction * t;
         
            // Ensure the normal is facing the ray origin for proper shading
            Vector3 correctedNormal = normal;
            if (normal.Dot(-ray.Direction) < 0)
            {
                correctedNormal = -normal;
            }

            return new RayHit(intersection, correctedNormal, ray.Direction, material);
        }

        /// <summary>
        /// No bounding box
        /// </summary>
        /// <returns>Null</returns>
        public BoundingBox? GetBounds() { return null; }

        /// <summary>
        /// The material of the plane.
        /// </summary>
        public Material Material { get { return this.material; } }
    }

}
