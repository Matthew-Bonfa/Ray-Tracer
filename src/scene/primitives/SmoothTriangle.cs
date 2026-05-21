using System;

namespace RayTracer
{
    /// <summary>
    /// A triangle that uses interpolated per-vertex normals for smooth shading. 
    /// </summary>
    public class SmoothTriangle : SceneEntity
    {
        private Vector3 v0, v1, v2;
        private Vector3 n0, n1, n2;
        private Material material;
        private BoundingBox bounds;

        /// <summary>
        ///  Construct a smooth triangle given three vertices and their normals. 
        /// </summary>
        /// <param name="v0">First vertex position</param>
        /// <param name="v1">Second vertex position</param>
        /// <param name="v2">Third vertex position</param>
        /// <param name="n0">First normal position</param>
        /// <param name="n1">Second normal position</param>
        /// <param name="n2">Third normal position</param>
        /// <param name="material">Material assigned to the triangle</param>
        public SmoothTriangle(Vector3 v0, Vector3 v1, Vector3 v2,
                              Vector3 n0, Vector3 n1, Vector3 n2,
                              Material material)
        {
            this.v0 = v0;
            this.v1 = v1;
            this.v2 = v2;
            this.n0 = n0;
            this.n1 = n1;
            this.n2 = n2;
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
            // Mostly the same as triangle class intersection but uses barcentric weight
            // to determine smooth coordinates.             
            Vector3 edge1 = v1 - v0;
            Vector3 edge2 = v2 - v0;

            Vector3 h = ray.Direction.Cross(edge2);
            double a = edge1.Dot(h);

            if (a > -Scene.EPSILON && a < Scene.EPSILON)
            {
                return null;
            }

            double f = 1.0 / a;
            Vector3 s = ray.Origin - v0;
            double u = f * s.Dot(h);

            if (u < 0.0 || u > 1.0)
            {
                return null;
            }

            Vector3 q = s.Cross(edge1);
            double v = f * ray.Direction.Dot(q);

            if (v < 0.0 || u + v > 1.0)
            {
                return null;
            }

            double t = f * edge2.Dot(q);

            if (t > Scene.EPSILON)
            {
                Vector3 hitPoint = ray.Origin + ray.Direction * t;

                // Calculates barycentric weights 
                double w = 1.0 - u - v;

                // Interpolates normals
                Vector3 interpolatedNormal = (n0 * w + n1 * u + n2 * v).Normalized();

                return new RayHit(hitPoint, interpolatedNormal, ray.Direction, this.material);
            }

            return null;
        }

        /// <summary>
        /// Gets the bounding box of the entity
        /// </summary>
        /// <returns>Bounding box of entity</returns>
        public BoundingBox GetBounds() { return bounds; }

        /// <summary>
        /// The material of the triangle.
        /// </summary>
        public Material Material { get { return this.material; } }
    }
}