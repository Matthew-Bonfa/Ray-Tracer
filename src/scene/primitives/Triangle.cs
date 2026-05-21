using System;

namespace RayTracer
{
    /// <summary>
    /// Class to represent a triangle in a scene represented by three vertices.
    /// </summary>
    public class Triangle : SceneEntity
    {
        private Vector3 v0, v1, v2;
        private Material material;
        private BoundingBox bounds;

        /// <summary>
        /// Construct a triangle object given three vertices.
        /// </summary>
        /// <param name="v0">First vertex position</param>
        /// <param name="v1">Second vertex position</param>
        /// <param name="v2">Third vertex position</param>
        /// <param name="material">Material assigned to the triangle</param>
        public Triangle(Vector3 v0, Vector3 v1, Vector3 v2, Material material)
        {
            this.v0 = v0;
            this.v1 = v1;
            this.v2 = v2;
            this.material = material;

            // Bounding box for triangle
            Vector3 min = Vector3.Min(v0, Vector3.Min(v1, v2)) - new Vector3(Scene.EPSILON, Scene.EPSILON, Scene.EPSILON);
            Vector3 max = Vector3.Max(v0, Vector3.Max(v1, v2)) + new Vector3(Scene.EPSILON, Scene.EPSILON, Scene.EPSILON);

            this.bounds = new BoundingBox(min, max);
        }

        /// <summary>
        /// Determine if a ray intersects with the triangle, and if so, return hit data.
        /// </summary>
        /// <param name="ray">Ray to check</param>
        /// <returns>Hit data (or null if no intersection)</returns>
        public RayHit Intersect(Ray ray)
        {
            // Uses Möller–Trumbore algorithm to determine the intersection
            // Directly computes intersection point without the equation of a plane

            Vector3 edge1 = v1 - v0;
            Vector3 edge2 = v2 - v0;

            Vector3 h = ray.Direction.Cross(edge2);
            double a = edge1.Dot(h);

            // Ray parallel to triangle
            if (a > -Scene.EPSILON && a < Scene.EPSILON)
            {
                return null;
            }

            // Computes the u barycentric coord
            double f = 1.0 / a;
            Vector3 s = ray.Origin - v0;
            double u = f * s.Dot(h);

            // Invalid u barycentric coordinate
            if (u < 0.0 || u > 1.0)
            {
                return null;
            }

            // Computes the v barycentric coord
            Vector3 q = s.Cross(edge1);
            double v = f * ray.Direction.Dot(q);

            // Invalid v barycentric coord
            if (v < 0.0 || u + v > 1.0)
            {
                return null;
            }

            // Intersection time value
            double t = f * edge2.Dot(q);

            // Intersection in front of ray and non parallel
            if (t > Scene.EPSILON)
            {
                Vector3 hitPoint = ray.Origin + ray.Direction * t;
                Vector3 normal = edge1.Cross(edge2).Normalized();

                return new RayHit(hitPoint, normal, ray.Direction, this.material);
            }

            // No hit
            return null;
        }

        /// <summary>
        /// The material of the triangle.
        /// </summary>
        public Material Material { get { return this.material; } }
    }
}
