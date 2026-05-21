using System;
using System.Collections.Generic;
using ImageMagick;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Threading;
using System.Linq;

namespace RayTracer
{
    /// <summary>
    /// Class to represent a ray traced scene, including the objects,
    /// light sources, and associated rendering logic.
    /// </summary>
    public class Scene
    {
        private SceneOptions options;
        private Camera camera;
        private Color ambientLightColor;
        private ISet<SceneEntity> entities;
        private ISet<PointLight> lights;
        private ISet<Animation> animations;

        // Area lights for soft shadows
        private ISet<AreaLight> areaLights;

        // Parameters not included 
        // Max amount of refraction and reflection ray calculations
        private const int RECURSION_DEPTH = 5;
        // Tolerance variable 
        public static double EPSILON = 1e-6;

        /// <summary>
        /// Construct a new scene with provided options.
        /// </summary>
        /// <param name="options">Options data</param>
        public Scene(SceneOptions options = new SceneOptions())
        {
            this.options = options;
            this.camera = new Camera(Transform.Identity);
            this.ambientLightColor = new Color(0, 0, 0);
            this.entities = new HashSet<SceneEntity>();
            this.lights = new HashSet<PointLight>();
            this.animations = new HashSet<Animation>();

            this.areaLights = new HashSet<AreaLight>();
        }

        /// <summary>
        /// Set the camera for the scene.
        /// </summary>
        /// <param name="camera">Camera object</param>
        public void SetCamera(Camera camera)
        {
            this.camera = camera;
        }

        /// <summary>
        /// Set the ambient light color for the scene.
        /// </summary>
        /// <param name="color">Color object</param>
        public void SetAmbientLightColor(Color color)
        {
            this.ambientLightColor = color;
        }

        /// <summary>
        /// Add an entity to the scene that should be rendered.
        /// </summary>
        /// <param name="entity">Entity object</param>
        public void AddEntity(SceneEntity entity)
        {
            this.entities.Add(entity);
            if (entity is ObjModel model)
            {
                model.BuildBVH();
            }
        }

        /// <summary>
        /// Add a point light to the scene that should be computed.
        /// </summary>
        /// <param name="light">Light structure</param>
        public void AddPointLight(PointLight light)
        {
            this.lights.Add(light);
        }

        /// <summary>
        /// Add an animation to the scene.
        /// </summary>
        /// <param name="animation">Animation object</param>
        public void AddAnimation(Animation animation)
        {
            this.animations.Add(animation);
        }

        /// <summary>
        /// Add a point light to the scene that should be computed.
        /// </summary>
        /// <param name="light">Light structure</param>
        public void AddAreaLight(AreaLight light)
        {
            this.areaLights.Add(light);
        }

        /// <summary>
        /// Render the scene to an output image. This is where the bulk
        /// of your ray tracing logic should go... though you may wish to
        /// break it down into multiple functions as it gets more complex!
        /// </summary>
        /// <param name="outputImage">Image to store render output</param>
        /// <param name="time">Time since start in seconds</param>
        public void Render(Image outputImage, double time = 0)
        {
            var stopwatch = Stopwatch.StartNew();
            int width = outputImage.Width;
            int height = outputImage.Height;

            double aspectRatio = (double)width / height;

            // Precompute image plane bounds
            double hFOV = Math.PI / 3.0; // 60 degrees
            double halfWidth = Math.Tan(hFOV * 0.5);
            double halfHeight = halfWidth / aspectRatio;

            Vector3 cameraPos = camera.Transform.Position;
            ApplyAnimations(time);

            // Remove the bellow code if it is causing problems
            // Uses multi threaded rendering to reduce render times (mostly for .obj models)
            object progressLock = new object();

            // Gets max number of threads
            ParallelOptions parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount
            };

            // Modified bellow code for legacy purposes, but just
            // decreased resoultion to render quicker for debugging.
            int step = 1;

            // Processes rows in parallel
            // Change this to a for loop if it is causing problems.
            Parallel.For(0, height, parallelOptions, y =>
            {
                for (int x = 0; x < width; x++)
                {
                    Color pixelColor;

                    int px = x * step;
                    int py = y * step;

                    if (options.AAMultiplier <= 1)
                    {
                        Ray primaryRay = GenerateCameraRay(
                            px,
                            py,
                            width,
                            height,
                            halfWidth,
                            halfHeight,
                            cameraPos
                        );
                        pixelColor = TraceRay(primaryRay, 0);
                    }
                    else
                    {
                        pixelColor = GetAntiAliasedColor(
                            px,
                            py,
                            width * options.AAMultiplier,
                            height * options.AAMultiplier,
                            halfWidth,
                            halfHeight,
                            cameraPos
                        );
                    }
                    outputImage.SetPixel(x, y, pixelColor);

                    // Fill step × step block in *full size* image
                    // for (int dy = 0; dy < step; dy++)
                    // {
                    //     for (int dx = 0; dx < step; dx++)
                    //     {
                    //         int fullX = px + dx;
                    //         int fullY = py + dy;

                    //         if (fullX < width && fullY < height)
                    //         {
                    //             outputImage.SetPixel(fullX, fullY, pixelColor);
                    //         }
                    //     }
                    // }
                }
            });

            stopwatch.Stop();
            Console.WriteLine($"Render time: {stopwatch.ElapsedMilliseconds} ms");
            Console.WriteLine($"Used {Environment.ProcessorCount} processor cores");
        }

        /// <summary>
        /// Fires a ray from the camera to specified pixel with viewing settings
        /// </summary>
        /// <param name="x">X pixel coordinate</param>
        /// <param name="y">y pixel coordinate</param>
        /// <param name="width">Image width</param>
        /// <param name="height">Image height</param>
        /// <param name="halfWidth">Half the width of the image plane at z = 1</param>
        /// <param name="halfHeight">Half the height of the image plane at z = 1</param>
        /// <param name="origin">Camera position</param>
        /// <returns>Ray from camera to the pixel</returns>
        private Ray GenerateCameraRay(int x, int y, int width, int height, double halfWidth, double halfHeight, Vector3 origin)
        {
            // Conversion to uv coordinates
            double u = ((x + 0.5) / width) * 2.0 - 1.0;
            double v = 1.0 - ((y + 0.5) / height) * 2.0;

            double scaledX = u * halfWidth;
            double scaledY = v * halfHeight;

            Vector3 direction = new Vector3(scaledX, scaledY, 1).Normalized();

            // Applies transform to camera.
            Vector3 rotatedDirection = camera.Transform.Apply(direction);

            return new Ray(origin, rotatedDirection);
        }

        /// <summary>
        /// Finds the SceneEntity that is the closest intersection facing
        /// the camera and computes the intersection.
        /// </summary>
        /// <param name="ray">The ray we want to find the closest hit for</param>
        /// <returns>RayHit of the closest intersection point or null 
        /// if no such point exists</returns>
        private RayHit FindClosestHit(Ray ray)
        {
            RayHit closestHit = null;
            double closestT = double.PositiveInfinity;

            Vector3 rayDirNormalized = ray.Direction.Normalized();

            foreach (var entity in entities)
            {
                RayHit hit = entity.Intersect(ray);
                if (hit == null) continue;

                double t = (hit.Position - ray.Origin).Dot(rayDirNormalized);
                if (t <= EPSILON) continue;

                if (t < closestT)
                {
                    closestT = t;
                    closestHit = hit;
                }
            }

            return closestHit;
        }


        /// <summary>
        /// Method to recursively track a ray's cummulitive colour 
        /// after reflecting and refracting.
        /// </summary>
        /// <param name="ray">The ray that we are currently tracking</param>
        /// <param name="depth">The current depth of recursion</param>
        /// <returns>The color of the ray according to the Whitted 
        /// Illumination Model</returns>
        private Color TraceRay(Ray ray, int depth)
        {
            // Prevents infinite recursion
            if (depth > RECURSION_DEPTH)
            {
                return new Color(0, 0, 0);
            }

            RayHit hit = FindClosestHit(ray);
            if (hit == null)
            {
                return new Color(0, 0, 0);
            }

            // Gets the local shading colour according to Phong's illumination model
            Color localColor = ComputeLighting(hit);

            Vector3 D = ray.Direction.Normalized();
            Vector3 N = hit.Normal.Normalized();

            // Calculates reflection for reflective surfaces
            if (hit.Material.Reflectivity > 0)
            {
                Ray reflectionRay = GenerateReflectionRay(hit);
                Color reflectedColor = TraceRay(reflectionRay, depth + 1);

                // Scale by reflectivity coefficient
                localColor += reflectedColor * hit.Material.Reflectivity;
            }

            // Calculates refraction for transparent surfaces
            if (hit.Material.Transmissivity > 0)
            {
                // Calculate the refractaction ray, null if TIR
                Ray? refractionRay = GenerateRefractionRay(hit, D);

                // Valid refraction
                if (refractionRay.HasValue)
                {
                    Color refractedColor = TraceRay(refractionRay.Value, depth + 1);
                    localColor += refractedColor * hit.Material.Transmissivity;
                }
                // Case when Total Internal Reflection occurs so we fallback to reflection
                // inside thr transmission channel
                else
                {
                    Ray reflectionRay = GenerateReflectionRay(hit);
                    Color reflectedColor = TraceRay(reflectionRay, depth + 1);
                    localColor += reflectedColor * hit.Material.Transmissivity;
                }
            }

            return localColor;
        }

        /// <summary>
        /// Calculates the local shading according to Phong's model
        /// using the diffuse reflection, specular reflection and 
        /// ambient reflection constant of non shadow rays.
        /// </summary>
        /// <param name="hit">The intersection of the ray and SceneEntity</param>
        /// <returns>The cummulive colour of the ray according to 
        /// Phong's illumination model</returns>
        private Color ComputeLighting(RayHit hit)
        {
            // Ambient reflection constant 
            Color result = hit.Material.AmbientColor * ambientLightColor;

            foreach (PointLight light in lights)
            {
                Vector3 L = (light.Position - hit.Position).Normalized();

                // Intersection point does not have direct path to a light source (Sj = 0)
                if (IsInShadow(hit, light.Position))
                {
                    continue;
                }

                result += ComputeBlinnPhong(hit, L, light.Color);
            }

            // Checks for shadow rays for area lights to generate soft shadows
            if (areaLights != null)
            {
                foreach (AreaLight light in areaLights)
                {

                    // Amount of random samples to produce
                    int samples = (int)Math.Pow(2, options.Quality);

                    // Generates samples and averages them out
                    for (int i = 0; i < samples; i++)
                    {
                        Vector3 samplePos = light.SamplePoint();
                        Vector3 L = (samplePos - hit.Position).Normalized();

                        if (!IsInShadow(hit, samplePos))
                        {
                            result += ComputeBlinnPhong(hit, L, light.Emission()) / samples;
                        }
                    }
                }
            }
            
            return result;
        }

        public Color ComputeBlinnPhong(RayHit hit, Vector3 L, Color color)
        {
            // Calcualtes Diffusion reflection
            double diffuse = Math.Max(0, hit.Normal.Dot(L));
            Color diffuseColor = hit.Material.DiffuseColor * color * diffuse;

            // Calculates Specular reflection
            Vector3 V = -hit.Incident.Normalized();
            Vector3 R = (2 * hit.Normal.Dot(L) * hit.Normal - L).Normalized();
            double specular = Math.Max(0, V.Dot(R));
            Color specularColor = hit.Material.SpecularColor * color * Math.Pow(specular, hit.Material.Shininess);
                
            return diffuseColor + specularColor;
        }

        /// <summary>
        /// Checks whether a ray is a shadow ray, i.e. the ray does
        /// not have direct vision to a light source.
        /// </summary>
        /// <param name="hit">Location of ray intersection</param>
        /// <param name="light">The coordinate of the light we are checking</param>
        /// <returns>boolean value of whether the ray intersection has 
        /// direct vision to the light source</returns>
        private bool IsInShadow(RayHit hit, Vector3 lightPos)
        {
            Vector3 L = (lightPos - hit.Position);
            double lightDist = L.LengthSq();

            Ray shadowRay = new Ray(hit.Position + EPSILON * L.Normalized(), L.Normalized());

            RayHit shadowHit = FindClosestHit(shadowRay);
            if (shadowHit != null && (shadowHit.Position - hit.Position).LengthSq() < lightDist)
            {
                return true; // blocked
            }

            return false; // visible
        }


        /// <summary>
        /// Calculates the corresponding reflection ray from the 
        /// ray intersection point.
        /// </summary>
        /// <param name="hit">The ray intersection for where we are 
        /// calculating the reflection ray</param>
        /// <returns>The reflection ray from the intersection point</returns>
        private Ray GenerateReflectionRay(RayHit hit)
        {
            Vector3 D = hit.Incident.Normalized();
            Vector3 R = D - 2 * D.Dot(hit.Normal) * hit.Normal;

            // Offsets along the normal direction avoiding self intersection.
            double sign = Math.Sign(R.Dot(hit.Normal));
            Vector3 origin = hit.Position + hit.Normal * EPSILON * sign;
            return new Ray(origin, R);
        }

        /// <summary>
        /// Calculates the ray of refraction from an intersection point of a
        /// SceneEntity
        /// </summary>
        /// <param name="hit">The intersection point of the ray and entity</param>
        /// <param name="D">Direction vector </param>
        /// <returns>The refraction ray if it exists and null otherwise</returns>
        private Ray? GenerateRefractionRay(RayHit hit, Vector3 D)
        {
            double n1 = 1.0; // refractive index of air
            double n2 = hit.Material.RefractiveIndex;
            Vector3 normal = hit.Normal;
            double cos_i = -D.Dot(normal);

            // Check if ray is exiting
            if (cos_i < 0)
            {
                cos_i = -cos_i;
                normal = -normal;
                (n1, n2) = (n2, n1);
            }

            double eta = n1 / n2;
            double k = 1 - eta * eta * (1 - cos_i * cos_i);

            // Total internal reflection no valid refraction ray
            if (k < 0)
            {
                return null;
            }

            // Calculate and return valid refraction ray
            Vector3 T = (eta * D + (eta * cos_i - Math.Sqrt(k)) * normal).Normalized();
            return new Ray(hit.Position + EPSILON * T, T);
        }

        /// <summary>
        /// Calculates the Anti-Aliased color of the pixel
        /// </summary>
        /// <param name="x">X pixel coordinate</param>
        /// <param name="y">y pixel coordinate</param>
        /// <param name="width">Image width</param>
        /// <param name="height">Image height</param>
        /// <param name="halfWidth">Half the width of the image plane at z = 1</param>
        /// <param name="halfHeight">Half the height of the image plane at z = 1</param>
        /// <param name="origin">Camera position</param>
        /// <returns>Color of Anti-Aliased ray</returns>
        private Color GetAntiAliasedColor(int x, int y, int width, int height, double halfWidth, double halfHeight, Vector3 origin)
        {
            Color totalColor = new Color(0, 0, 0);
            // Fires options.AAMultiplier squared rays at pixel location and averages values out
            for (int j = 0; j < options.AAMultiplier; j++)
            {
                for (int k = 0; k < options.AAMultiplier; k++)
                {
                    // Converts to uv coordinates
                    double u = ((x * options.AAMultiplier + j + 0.5) / width) * 2.0 - 1.0;
                    double v = 1.0 - ((y * options.AAMultiplier + k + 0.5) / height) * 2.0;

                    double scaledX = u * halfWidth;
                    double scaledY = v * halfHeight;

                    Vector3 direction = new Vector3(scaledX, scaledY, 1).Normalized();

                    // Applies transform to camera.
                    Vector3 rotatedDirection = camera.Transform.Apply(direction);

                    totalColor += TraceRay(new Ray(origin, rotatedDirection), 0);
                }
            }
            return totalColor / (options.AAMultiplier * options.AAMultiplier);
        }

        /// <summary>
        /// Applies animations to relevant SceneEntities with respect to the
        /// current time of animation.
        /// </summary>
        /// <param name="time">The current time/frame being rendered</param>
        private void ApplyAnimations(double time)
        {
            foreach (Animation animation in animations)
            {
                if (animation is SimpleAnimation simpleAnim)
                {
                    // Calculates current frame based on time
                    int currentFrame = (int)(time * options.FramesPerSecond);

                    // Calculates total transformation since start
                    Vector3 totalTranslation = simpleAnim.TranslationPerFrame * currentFrame;

                    // Accumulates rotation
                    Quaternion totalRotation = Quaternion.Identity;
                    for (int i = 0; i < currentFrame; i++)
                    {
                        totalRotation = totalRotation * simpleAnim.RotationPerFrame;
                    }

                    Transform animTransform = new Transform(totalTranslation, totalRotation);

                    // Applies the animation to entity
                    if (simpleAnim.Entity is ObjModel objModel)
                    {
                        objModel.SetAnimationState(animTransform);
                    }
                }
            }
        }
    }
}