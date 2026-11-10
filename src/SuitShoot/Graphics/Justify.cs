namespace SuitShoot.Graphics;

/// <summary>
/// Text justification, from the engine layer. 2009 drew every string at a top-left <c>Point</c> and centred by hand
/// with <c>MeasureString</c> (e.g. frmSuitShoot.cs:5961-5962); this is here for later screens that align text.
/// </summary>
public enum Justify
{
    Left,
    Centre,
    Right,
}
