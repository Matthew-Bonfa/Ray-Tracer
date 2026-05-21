[![Review Assignment Due Date](https://classroom.github.com/assets/deadline-readme-button-22041afd0340ce965d47ae6ef1cefeee28c7c493a6346c4f15d667ab976d596c.svg)](https://classroom.github.com/a/oMRiv2DB)

# COMP30019 - Project 1 - Ray Tracer

**Name:** Matthew Bonfa \
**Student Number:** 1448023 \
**Username:** mbonfa \
**Email:** mbonfa@student.unimelb.edu.au

## Completed stages

<!---
Tip: To tick, place an x between the square brackes [ ], like so: [x]
-->

##### Stage 1

- [x] Stage 1.1 - Familiarise yourself with the template
- [x] Stage 1.2 - Implement vector mathematics
- [x] Stage 1.3 - Fire a ray for each pixel
- [x] Stage 1.4 - Calculate ray-entity intersections
- [x] Stage 1.5 - Output primitives as solid colours

##### Stage 2

- [x] Stage 2.1 - Illumination
- [x] Stage 2.2 - Shadow rays
- [x] Stage 2.3 - Reflection rays
- [x] Stage 2.4 - Refraction rays
- [x] Stage 2.5 - The Whitted Illumination Model

##### Stage 3

- [x] Stage 3.1 - Advanced features
- [x] Stage 3.2 - Advanced add-ons
  - [x] A.1 - Anti-aliasing
  - [x] A.2 - Soft shadows
  - [ ] A.3 - Depth of field blur
  - [ ] A.4 - Motion blur
  - [ ] B.1 - Color texture mapping
  - [ ] B.2 - Bump or normal mapping
  - [ ] B.3 - Procedural textures
  - [x] C.1 - Simple animation
  - [ ] C.2 - Keyframe animation
  - [ ] C.3 - Camera animation

To improve the performance of the ray tracer, the biggest optimisations I made are using Moller-Trumbore algorithm to determine intersections for triangles. I also implemented BVH trees for .obj models to drastically speed up intersection calculations.

Additionally, I added multi-threading to parallelise the ray tracing, but depending on the system, this may cause problems. To fix this, go into scene and go into the render method and update line 146 and remove the multi threaded set up code prior to this.

To move the camera I simply apply the parsed transform that is stored in camera to all the vectors fired from the camera.

To render .obj models, I first parse the .obj line by line checking for the v, vn and f tags. I parse and store all vertex, vertex normal and face information to construct the model from smooth triangles, which utilise the vertex normals to smooth out the surface. For intersections, I store all the triangles in a BVH tree and traverse this tree to locate the triangle of closest intersection to drastically speed up render time.

To perform anti-aliasing, I take the pixel that I am currently rendering and divide into the AAmultiplier squared sub pixels, fire a ray for each of these sub pixels and average out the values.

To perform soft shadows, I first had to create a material type for emissive materials. I also had to create a new type of light, which is an area light. For my approach, I chose to only have rectangular area lights. Then, to produce the soft shadows, for each ray, I sample 2 to the power of -q random shadow rays to some point on the area lights and average out the result.

For this to be implemented, you must define a light to be an area light in the scene file. This is done as such:

AreaLight "Name" (pos) (width) (height) (color) intensity

For simple animations, I created a way to apply the transformations to strictly only to models. It applies transformations and rotations, about an axis and not orbiting, before the frame is rendered.

## Final scene render

![My final render](images/final_scene.gif)

This render took **54** minutes and **27** seconds on my PC.

I used the following command to render the image exactly as shown:

```
dotnet run -- -f tests/final_scene.txt -o final_scene.png -m 24 -s 24 -x 3 -q 5
```

## Sample outputs

###### Sample 1

```
dotnet run -- -f tests/sample_scene_1.txt -o images/sample_scene_1.png
```

<p float="left">
  <img src="images/sample_scene_1_s1.png" />
  <img src="images/sample_scene_1_s2.png" /> 
</p>

###### Sample 2

```
dotnet run -- -f tests/sample_scene_2.txt -o images/sample_scene_2.png
```

<p float="left">
  <img src="images/sample_scene_2_s1.png" />
  <img src="images/sample_scene_2_s2.png" /> 
</p>

## References

_You must list any references you used - add them here!_

https://en.wikipedia.org/wiki/M%C3%B6ller%E2%80%93Trumbore_intersection_algorithm Helped with implementing moller trumbore triangle intersections.

https://en.wikipedia.org/wiki/Bounding_volume_hierarchy and
https://www.youtube.com/watch?v=C1H4zIiCOaI&ab_channel=SebastianLague for implementing BVH.

https://www.youtube.com/watch?v=h00_tlRFI10&ab_channel=GetIntoGameDev to help with soft shadows.
