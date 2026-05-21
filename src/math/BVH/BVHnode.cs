using System.Collections.Generic;

namespace RayTracer
{
    /// <summary>
    /// Node in a BVH tree for optimised intersection calculations
    /// </summary>
    public class BVHNode
    {
        public BoundingBox Bounds;
        public BVHNode Left;
        public BVHNode Right;
        public SceneEntity Leaf;

        /// <summary>
        /// Checks if node is a leaf node
        /// </summary>
        /// <returns>Return true if leaf node</returns>
        public bool IsLeaf()
        {
            return Leaf != null;
        }
    }
}