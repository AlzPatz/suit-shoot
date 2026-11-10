namespace SuitShoot.Flow;

/// <summary>
/// A game screen: entered once, updated every fixed 60 Hz logic step, exited on change. <typeparamref name="TStep"/>
/// is what a step hands the screen (the game's input state and draw list); the flow library does not know its shape.
/// There is no Draw: a screen records its drawing into the step's draw list, which the game replays every frame.
/// </summary>
public interface IScreen<TStep>
{
    string Name { get; }

    void Enter();

    /// <summary>One logic step. The screen may ask its <see cref="ScreenManager{TStep}"/> to change screen.</summary>
    void Update(TStep step);

    void Exit();
}
