using Pawtchwork; var gc = GameController.I; for (int i = 0; i < 12 && gc.Current == GameController.State.Playing; i++) gc.Hint(); "state " + gc.Current
