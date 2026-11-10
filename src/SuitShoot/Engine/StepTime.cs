namespace SuitShoot.Engine;

/// <summary>
/// The timing model of one fixed logic step (Q1). One step is 1/60 s. <see cref="Ms"/> is the step's share of whole
/// milliseconds, ⌊(n+1)·1000/60⌋ − ⌊n·1000/60⌋, which is 16 or 17, so any 60 consecutive steps sum to exactly
/// 1000 ms.
/// </summary>
/// <remarks>
/// How the 2009 time sources are ported: <c>frameTIME</c> (double seconds, frmSuitShoot.cs:1677) becomes
/// <see cref="Seconds"/>; <c>timeamount</c> (int ms, frmSuitShoot.cs:1678) and
/// <c>frameTimer.ElapsedMilliseconds − frameFPSlasttime</c> become <see cref="Ms"/>.
/// </remarks>
/// <param name="Step">The zero-based step number (the step that completes tick <c>Step + 1</c>).</param>
public readonly record struct StepTime(int Step)
{
    /// <summary>Length of one step in seconds.</summary>
    public const double Seconds = 1.0 / 60.0;

    /// <summary>
    /// Whole milliseconds of this step: ⌊(n+1)·1000/60⌋ − ⌊n·1000/60⌋ (integer division is the floor for n ≥ 0).
    /// </summary>
    public int Ms => (int)(((long)Step + 1) * 1000 / 60) - (int)((long)Step * 1000 / 60);
}
