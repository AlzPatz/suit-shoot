System.IO.Directory.SetCurrentDirectory(AppContext.BaseDirectory);
Yak2D.Launcher.Run(new SuitShoot.SuitShootApp());

// The first line runs before anything else: yak2d resolves StartupConfig.TextureFolderRootName and FontFolder against
// the current directory, so it is made the output folder, whatever directory the app was started from.
