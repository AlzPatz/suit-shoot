using SuitShoot.Engine;
using SuitShoot.Graphics;

namespace SuitShoot.Screens;

/// <summary>
/// What one fixed step hands a game screen (the app's <c>TStep</c> for <see cref="Flow.IScreen{TStep}"/>): the step's
/// latched input, its time, and the draw list the screen records into.
/// </summary>
public sealed record GameStep(StepInputState Input, StepTime Time, ISpriteDraw Draw);
