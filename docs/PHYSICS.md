# Flight physics

The Godot root calls a kinematic solver at 120 Hz. The vehicle has a normalized mass of 1 kg in the lesson model. Thrust, gravity, support and alignment are specified as acceleration (force divided by mass). The rocket stays upright. Aerodynamics, fuel depletion, orbital mechanics and rotational dynamics are outside the local model.

## Coordinates and integration

Up is positive in the solver. The view changes the sign of Y when it converts each metre to screen pixels. Earth uses 4.3 px/m and follows the centered rocket vertically. The lunar view uses 3.75 px/m and a pad-center anchor. It holds the scene steady during normal descent and follows climbs above about 41 m. Both scales refer to the 1280×720 logical canvas. The illustrated rocket size and background perspective are art choices.

Each step holds applied acceleration constant and integrates it once.

- `aᵧ = T/m − g` during powered flight. At rest on Earth, the support acceleration cancels weight.
- `vᵧ(t + Δt) = vᵧ(t) + aᵧ Δt`.
- `y(t + Δt) = y(t) + vᵧ(t) Δt + ½ aᵧ Δt²`.
- Engine off means `vᵧ = vᵧ₀ − gt` and `y = y₀ + vᵧ₀t − ½gt²`.

At Earth, gravity is 9.81 m/s² and full thrust is 14 m/s². Net upward acceleration is 4.19 m/s². The first crossing of 200 m displays the release prompt. The solver continues stepping under the current input. Release after the prompted powered climb starts a two-second observation. Refiring resets its timer. An early release can lead back to the pad or be followed by a fresh burn. A climb beyond 460 m prompts a local retry.

At the Moon, the initial state is 40 m above the pad, 3 m/s down, 4 m right of center, and zero lateral speed. Gravity is 1.62 m/s² and full thrust is 4 m/s². Initial full-thrust braking distance is `3² / [2 × (4 − 1.62)]`, about 1.89 m. Full thrust can reverse descent and cause ascent. An ascent above 100 m prompts a local retry.

Sinag applies lateral acceleration `clamp(-0.62*x - 1.45*vx, -2, 2)` m/s² during approach. The control affects X independently of vertical motion. The first descending intersection with pad-top height is solved inside the timestep. Touchdown evaluation takes the velocity at the contact time and allows at most 5 m/s down and 3 m/s sideways. Both feet (2 m to either side) must fit within a pad half-width of 24 m. These are beginner game limits. A successful touchdown secures the vehicle at height zero and stops motion.

## Physics overlay

Lavender arrows show downward gravity. Orange arrows represent thrust, pad support or lateral correction when present. Mint represents actual velocity using the horizontal and vertical components in m/s. Acceleration arrows and velocity arrows use independent display scales with readability adjustments. Numeric readings use the underlying simulation.

The automatic cinematic starts from the centered Earth flight framing while the rocket is still rising. It condenses the later ascent, orbital transfer and lunar arrival maneuvers. The illustrated spacecraft matches the playable landing position at the handoff.
