using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RayTracer
{
    public class ObjModel : SceneEntity
    {
        private string objFilePath;
        private Transform originalTransform;
        private Material material;
        private List<SmoothTriangle> faces;

        // Store original geometry data
        private List<Vector3> originalVertices;
        private List<Vector3> originalNormals;
        private List<int[]> faceIndices; // Store vertex/normal indices

        // BVH tree
        private BVHNode bvhRoot;


        public ObjModel(string objFilePath, Transform transform, Material material)
        {
            this.objFilePath = objFilePath;
            this.originalTransform = transform;
            this.material = material;

            this.originalVertices = new List<Vector3>();
            this.originalNormals = new List<Vector3>();
            this.faceIndices = new List<int[]>();
            this.faces = new List<SmoothTriangle>();

            LoadModel();
            BuildFaces(Transform.Identity); // Start with no animation
        }

        /// <summary>
        /// Loads the .obj model data
        /// </summary>
        private void LoadModel()
        {
            string[] lines = File.ReadAllLines(objFilePath);

            for (int i = 0; i < lines.Length; i++)
            {
                string[] line = lines[i].Split();
                if (line.Length != 4) continue;

                // Vertex case
                if (line[0] == "v")
                {
                    originalVertices.Add(new Vector3(
                        double.Parse(line[1]),
                        double.Parse(line[2]),
                        double.Parse(line[3])
                    ));
                }
                // Vertex Normal case
                else if (line[0] == "vn")
                {
                    originalNormals.Add(new Vector3(
                        double.Parse(line[1]),
                        double.Parse(line[2]),
                        double.Parse(line[3])
                    ).Normalized());
                }
                // Face case
                else if (line[0] == "f")
                {
                    int[] faceData = new int[6];

                    // Assembles vertex and vertex normal information for face
                    for (int j = 0; j < 3; j++)
                    {
                        string[] parts = line[j + 1].Split('/');
                        faceData[j * 2] = int.Parse(parts[0]) - 1;     // vertex index
                        faceData[j * 2 + 1] = int.Parse(parts[2]) - 1; // normal index
                    }

                    // Stores assembled face information for construction
                    faceIndices.Add(faceData);
                }
            }
        }

        /// <summary>
        /// Builds the model by converting face information into smooth triangles.
        /// </summary>
        /// <param name="animationTransform">Transform relevant for animating the model</param>
        private void BuildFaces(Transform animationTransform)
        {
            faces.Clear();

            // Combines the original transform with animation transform
            Transform totalTransform = CombineTransforms(originalTransform, animationTransform);

            // Constructs each face of the model
            foreach (int[] faceData in faceIndices)
            {
                Vector3[] verts = new Vector3[3];
                Vector3[] norms = new Vector3[3];

                for (int j = 0; j < 3; j++)
                {
                    int vIndex = faceData[j * 2];
                    int nIndex = faceData[j * 2 + 1];

                    // Applies combined transform to vertices
                    verts[j] = totalTransform.Apply(originalVertices[vIndex]);

                    // Applies only rotation to normals (no translation or scaling)
                    norms[j] = totalTransform.Rotation.Rotate(originalNormals[nIndex]).Normalized();
                }

                faces.Add(new SmoothTriangle(verts[0], verts[1], verts[2], norms[0], norms[1], norms[2], material));
            }
        }

        /// <summary>
        /// Combines model transformation with animation transformations.
        /// </summary>
        /// <param name="original">Model transformation</param>
        /// <param name="animation">Animation transformation</param>
        /// <returns>The combined transformation</returns>
        private Transform CombineTransforms(Transform original, Transform animation)
        {
            // Rotates the translation by original rotation
            Vector3 finalPosition = original.Position + original.Rotation.Rotate(animation.Position);
            Quaternion finalRotation = original.Rotation * animation.Rotation;
            double finalScale = original.Scale * animation.Scale;

            return new Transform(finalPosition, finalRotation, finalScale);
        }


        /// <summary>
        /// Calculates the intersection point of a ray and the model.
        /// </summary>
        /// <param name="ray">Incoming ray</param>
        /// <returns>RayHit intersection with the model if applicable</returns>
        public RayHit Intersect(Ray ray)
        {
            return IntersectBVH(ray, bvhRoot, double.MaxValue);
        }

        public Material Material { get { return this.material; } }

        /// <summary>
        /// Sets any animation transformations for simple animation.
        /// </summary>
        /// <param name="animationTransform"></param>
        public void SetAnimationState(Transform animationTransform)
        {
            BuildFaces(animationTransform);
            BuildBVH();
        }

        /// <summary>
        /// Builds the BVH tree data structure.
        /// </summary>
        public void BuildBVH()
        {
            bvhRoot = BuildBVH(faces);
        }

        /// <summary>
        /// Takes the list of smooth triangles and constructs the BVH tree
        /// for optimised intersection calculations.
        /// </summary>
        /// <param name="tris">List of smooth triangles</param>
        /// <returns>The root BVH node of the tree</returns>
        private BVHNode BuildBVH(List<SmoothTriangle> tris)
        {
            // Base cases
            if (tris.Count == 0)
            {
                return null;
            }

            if (tris.Count == 1)
            {
                return new BVHNode
                {
                    Bounds = tris[0].GetBounds(),
                    Leaf = tris[0]
                };
            }

            // Computes the bounds of the node
            BoundingBox bounds = tris[0].GetBounds();
            foreach (var t in tris.Skip(1))
            {
                bounds = BoundingBox.Union(bounds, t.GetBounds());
            }

            // Decides where to split the axis.
            Vector3 extent = bounds.Max - bounds.Min;
            int axis = extent.X > extent.Y && extent.X > extent.Z ? 0 : extent.Y > extent.Z ? 1 : 2;

            // Sorts by centroid position of bounding boxes.
            tris.Sort((a, b) =>
                a.GetBounds().Centroid()[axis].CompareTo(
                b.GetBounds().Centroid()[axis]));

            int mid = tris.Count / 2;
            var leftList = tris.Take(mid).ToList();
            var rightList = tris.Skip(mid).ToList();

            return new BVHNode
            {
                Bounds = bounds,
                Left = BuildBVH(leftList),
                Right = BuildBVH(rightList)
            };
        }

        /// <summary>
        /// Finds where a ray intersects with the model using the 
        /// BVH to efficiently find the triangle of intersection.
        /// </summary>
        /// <param name="ray">Incoming ray we are checking for an intersection with</param>
        /// <param name="node">THe node that </param>
        /// <param name="closestT"></param>
        /// <returns></returns>
        private RayHit IntersectBVH(Ray ray, BVHNode node, double closestT)
        {
            // No node
            if (node == null)
            {
                return null;
            }

            // No intersection
            if (!node.Bounds.Intersect(ray))
            {
                return null;
            }

            // Case when a node is a triangle
            if (node.IsLeaf())
            {
                // Gets intersection location and time
                var hit = node.Leaf.Intersect(ray);
                if (hit == null)
                {
                    return null;
                }

                double t = (hit.Position - ray.Origin).Length();
                return t < closestT ? hit : null;
            }

            // Recursively iterates through the tree until we locate a leaf node
            RayHit leftHit = IntersectBVH(ray, node.Left, closestT);
            if (leftHit != null)
            {
                closestT = (leftHit.Position - ray.Origin).Length();
            }

            RayHit rightHit = IntersectBVH(ray, node.Right, closestT);

            if (rightHit != null)
            {
                return rightHit;
            }
            return leftHit;
        }
    }
}