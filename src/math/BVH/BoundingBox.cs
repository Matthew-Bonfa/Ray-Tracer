using System;

namespace RayTracer
{
    /// <summary>
    /// Struct utilised to represent a bounding box of entities
    /// for the BVH algorithm. 
    /// </summary>
    public struct BoundingBox
    {
        public Vector3 Min { get; }
        public Vector3 Max { get; }

        /// <summary>
        /// Initializes bounding box.
        /// </summary>
        /// <param name="min">Start of the bounding box</param>
        /// <param name="max">End of the bounding box</param>
        public BoundingBox(Vector3 min, Vector3 max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>
        /// Creates a bounding box that is the combination of two other 
        /// bounding boxes.
        /// </summary>
        /// <param name="a">First bounding box</param>
        /// <param name="b">Second bounding box</param>
        /// <returns>Bounding box of union</returns>
        public static BoundingBox Union(BoundingBox a, BoundingBox b)
        {
            return new BoundingBox(
                Vector3.Min(a.Min, b.Min),
                Vector3.Max(a.Max, b.Max)
            );
        }

        /// <summary>
        /// Calculates 
        /// </summary>
        /// <returns></returns>
        public Vector3 Centroid()
        {
            return (Min + Max) * 0.5;
        }

        /// <summary>
        /// Checks if a ray intersects with a bounding box. This uses
        /// the slab method.
        /// </summary>
        /// <param name="ray">Ray that we are checking intersection for</param>
        /// <param name="tMin">Time when entry occurs</param>
        /// <param name="tMax">Time when exit occurs</param>
        /// <returns>True if ray intersects otherwise false</returns>
        public bool Intersect(Ray ray, double tMin = 0.0, double tMax = double.MaxValue)
        {
            for (int axis = 0; axis < 3; axis++)
            {
                // Performs slab method calculations
                double origin = axis == 0 ? ray.Origin.X : (axis == 1 ? ray.Origin.Y : ray.Origin.Z);
                double direction = axis == 0 ? ray.Direction.X : (axis == 1 ? ray.Direction.Y : ray.Direction.Z);
                double min = axis == 0 ? Min.X : (axis == 1 ? Min.Y : Min.Z);
                double max = axis == 0 ? Max.X : (axis == 1 ? Max.Y : Max.Z);

                double invD = 1.0 / direction;
                double t0 = (min - origin) * invD;
                double t1 = (max - origin) * invD;

                // Swaps if  the ray direction is negative
                if (invD < 0.0)
                {
                    double temp = t0;
                    t0 = t1;
                    t1 = temp;
                }

                tMin = Math.Max(t0, tMin);
                tMax = Math.Min(t1, tMax);

                // No intersection 
                if (tMax < tMin)
                {
                    return false;
                }
            }

            return true;
        }

    }
}