namespace SuitShoot.Screens;

/// <summary>
/// The form fields the 2009 title and menu shared, as the title left them at the handover to the menu: boolDoingStars
/// (frmSuitShoot.cs:746), menuBorderY (:757), boolBorderDone (:759), menuItemMoveComplete (:762), menuItemShakeCount
/// (:764), menuStartY/menuHighScoreY/menuExitY (:768-770), StartX/HighScoreX/ExitX (:771-773), menuItemMoveSpeed (:775),
/// MenuJudderMovement (:778) and boolMenuItemsComplete (:779). <see cref="TitleScreen"/> fills it; <see cref="MenuScreen"/>
/// starts from it on Enter.
/// </summary>
/// <remarks>
/// The dust bits themselves are not in it: the title and the menu already share one <see cref="Game.EffectsModel"/>
/// (AppScreens), as the form's one dustBits array (:467-470).
/// </remarks>
/// <param name="ViaQ">True for the q skip (frmSuitShoot.cs:6618-6623, which sets boolMainMenuNeedsOptionsAnimation);
/// false for the natural end (:1721-1723).</param>
/// <param name="StartX">frmSuitShoot.cs:771.</param>
/// <param name="HighScoreX">frmSuitShoot.cs:772.</param>
/// <param name="ExitX">frmSuitShoot.cs:773.</param>
/// <param name="MenuItemMoveComplete">frmSuitShoot.cs:762.</param>
/// <param name="MenuItemShakeCount">frmSuitShoot.cs:764.</param>
/// <param name="MenuItemMoveSpeed">frmSuitShoot.cs:775.</param>
/// <param name="MenuJudderMovement">frmSuitShoot.cs:778.</param>
/// <param name="BoolMenuItemsComplete">frmSuitShoot.cs:779.</param>
/// <param name="MenuStartY">frmSuitShoot.cs:768.</param>
/// <param name="MenuHighScoreY">frmSuitShoot.cs:769.</param>
/// <param name="MenuExitY">frmSuitShoot.cs:770.</param>
/// <param name="MenuBorderY">frmSuitShoot.cs:757.</param>
/// <param name="BoolBorderDone">frmSuitShoot.cs:759.</param>
/// <param name="BoolDoingStars">frmSuitShoot.cs:746.</param>
public sealed record TitleMenuState(
    bool ViaQ,
    int StartX,
    int HighScoreX,
    int ExitX,
    int MenuItemMoveComplete,
    int MenuItemShakeCount,
    int MenuItemMoveSpeed,
    int MenuJudderMovement,
    bool BoolMenuItemsComplete,
    int MenuStartY,
    int MenuHighScoreY,
    int MenuExitY,
    int MenuBorderY,
    bool BoolBorderDone,
    bool BoolDoingStars);
