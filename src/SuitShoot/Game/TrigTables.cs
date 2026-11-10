namespace SuitShoot.Game;

/// <summary>
/// The form's whole-degree sine and cosine tables (frmSuitShoot.cs:37-38), filled as frmSuitShoot_Load does
/// (frmSuitShoot.cs:955-961). <see cref="Particle"/> reads them in place of the 2009 <c>ref double[] sintable/costable</c>.
/// </summary>
public static class TrigTables
{
    public static readonly double[] SinTable = new double[360]; // frmSuitShoot.cs:37
    public static readonly double[] CosTable = new double[360]; // frmSuitShoot.cs:38

    static TrigTables()
    {
        //Set up sin and cos tables
        for (int i = 0; i < 360; i++) // frmSuitShoot.cs:955
        {
            SinTable[i] = Math.Sin(((2.0 * Math.PI) / 360.0) * (1.0 * i)); // frmSuitShoot.cs:957
            CosTable[i] = Math.Cos(((2.0 * Math.PI) / 360.0) * (1.0 * i)); // frmSuitShoot.cs:958
        }
    }
}
