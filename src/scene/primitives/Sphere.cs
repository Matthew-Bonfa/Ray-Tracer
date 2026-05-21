using System;

namespace RayTracer
{
    /// <summary>
    /// Class to represent an (infinite) plane in a scene.
    /// </summary>
    public class Sphere : SceneEntity
    {
        private Vector3 center;
        private double radius;
        private Material material;
        private BoundingBox bounds;

        /// <summary>
        /// Construct a sphere given its center point and a radius.
        /// </summary>
        /// <param name="center">Center of the sphere</param>
        /// <param name="radius">Radius of the spher</param>
        /// <param name="material">Material assigned to the sphere</param>
        public Sphere(Vector3 center, double radius, Material material)
        {
            this.center = center;
            this.radius = radius;
            this.material = material;

            // Bounding box for sphere.
            Vector3 rVec = new Vector3(radius, radius, radius);
            bounds = new BoundingBox(center - rVec, center + rVec);
        }

        /// <summary>
        /// Determine if a ray intersects with the sphere, and if so, return hit data.
        /// </summary>
        /// <param name="ray">Ray to check</param>
        /// <returns>Hit data (or null if no intersection)</returns>
        public RayHit Intersect(Ray ray)
        {
            Vector3 L = ray.Origin - center;

            double a = ray.Direction.Dot(ray.Direction); // Should be 1 if normalized
            double b = 2 * ray.Direction.Dot(L);
            double c = L.Dot(L) - radius * radius;

            double discriminant = b * b - 4 * a * c;

            // No intersection early check
            if (discriminant < 0)
            {
                return null;
            }
            
            double sqrtDiscriminant = Math.Sqrt(discriminant);

            double t1 = (-b - sqrtDiscriminant) / (2 * a);
            double t2 = (-b + sqrtDiscriminant) / (2 * a);

            // Choose nearest positive t
            double t = (t1 > Scene.EPSILON) ? t1 : ((t2 > Scene.EPSILON) ? t2 : -1);

            // Both intersections are behind origin
            if (t < 0)
            {
                return null;
            }

            // Calculates the hitpoint and normal at the hit location
            Vector3 hitPoint = ray.Origin + ray.Direction * t;
            Vector3 normal = (hitPoint - center).Normalized();

            return new RayHit(hitPoint, normal, ray.Direction, material);
        }
         
        /// <summary>
        /// The material of the sphere.
        /// </summary>
        public Material Material { get { return this.material; } }
    }

}
