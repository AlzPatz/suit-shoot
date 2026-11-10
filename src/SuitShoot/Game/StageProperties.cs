namespace SuitShoot.Game;

/// <summary>The 12 stages, in 2009 order (frmSuitShoot.cs:525-540).</summary>
public enum GAME_Stage // frmSuitShoot.cs:525
{
    //The 12 different 'levels' (0 to 11)           //Bullet Change Notes
    DIAMONDS_NO_FORMATION,                          //Single Blue          // frmSuitShoot.cs:528
    DIAMONDS_FORMATION_CLUBS_SINGLE,                                       // frmSuitShoot.cs:529
    DIAMONDS_AND_CLUBS_FORMATION_HEARTS_SINGLE,     //Double Blue          // frmSuitShoot.cs:530
    DIAMONDS_SHOWER,                                //Triple Blue          // frmSuitShoot.cs:531
    HEARTS_SINGLE,                                                         // frmSuitShoot.cs:532
    DIAMONDS_FORMATION_SPADES_SINGLE,               //Single Red           // frmSuitShoot.cs:533
    DIAMONDS_AND_CLUBS_SHOWER,                                             // frmSuitShoot.cs:534
    DIAMONDS_HEARTS_CLUBS_SHOWER,                   //Double Red           // frmSuitShoot.cs:535
    CLUBS_SHOWER,                                                          // frmSuitShoot.cs:536
    DIAMONDS_HEARTS_CLUBS_SHOWER_AND_SPADES_SINGLE, //Triple Red           // frmSuitShoot.cs:537
    SPADES_SHOWER,                                                         // frmSuitShoot.cs:538
    DIAMONDS_IN_ROWS,                                                      // frmSuitShoot.cs:539
}

/// <summary>
/// One stage's tuning (frmSuitShoot.cs:555-594), fields in the 2009 order and names. Filled by
/// <see cref="StageTable.SetUpGameProperties"/>. <see cref="SPADES_BulletSpeed"/> is declared but never set or read in
/// 2009, so it stays 0.
/// </summary>
public struct StageProperties // frmSuitShoot.cs:555
{
    public int MaxNumberOfEnemies; // frmSuitShoot.cs:557

    public double HEARTS_MoveProb; // frmSuitShoot.cs:559
    public double HEARTS_MoveRate; // frmSuitShoot.cs:560
    public double HEARTS_MoveBarrier; // frmSuitShoot.cs:561
    public double HEARTS_Accuracey; // frmSuitShoot.cs:562
    public double HEARTS_MinYSpeed; // frmSuitShoot.cs:563
    public double HEARTS_MaxYSpeed; // frmSuitShoot.cs:564
    public double HEARTS_Prob; // frmSuitShoot.cs:565

    public double SPADES_FireRate; // frmSuitShoot.cs:567
    public double SPADES_AvoidanceSpeedMultiple; // frmSuitShoot.cs:568
    public double SPADES_Accuracey; // frmSuitShoot.cs:569
    public double SPADES_StateChangeDuration; // frmSuitShoot.cs:570
    public double SPADES_MaxXSpeed; // frmSuitShoot.cs:571
    public double SPADES_Acceleration; // frmSuitShoot.cs:572
    public double SPADES_BulletSpeed; // frmSuitShoot.cs:573 never assigned in 2009
    public double SPADES_MinYSpeed; // frmSuitShoot.cs:574
    public double SPADES_MaxYSpeed; // frmSuitShoot.cs:575
    public double SPADES_Prob; // frmSuitShoot.cs:576

    public double CLUBS_InitialSpeed; // frmSuitShoot.cs:578
    public double CLUBS_MaxSpeed; // frmSuitShoot.cs:579
    public double CLUBS_Acceleration; // frmSuitShoot.cs:580
    public double CLUBS_Prob; // frmSuitShoot.cs:581

    public double DIAMONDS_MinYSpeed; // frmSuitShoot.cs:583
    public double DIAMONDS_MaxYSpeed; // frmSuitShoot.cs:584
    public double DIAMONDS_Prob; // frmSuitShoot.cs:585

    public double EnemySpacing; //Spacing between enemies in formation // frmSuitShoot.cs:587
    public int TimeBetweenEnemies; // frmSuitShoot.cs:588

    public string stageMessage; // frmSuitShoot.cs:590 (set by the defaults loop before use)
    public string stageDescription; // frmSuitShoot.cs:591 (set by the defaults loop before use)

    public double percentageNeedForPowerUp; // frmSuitShoot.cs:593
}
