using Pawtchwork;
// bake the wallpaper previews (a coroutine on GameUI: loading a level stops the controller's own coroutines)
GameUI.I.StartCoroutine(GameController.I.BakeWallpapers());
"started"
