using Game.Model;
using Game.WinForms.Controllers;
using Game.WinForms.View;

namespace Game.WinForms;

internal static class Program
{
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var model = new GameModel();
        var mainForm = new MainForm();
        var renderer = new GridRenderer();
        var sounds = new SoundEffects();
        using var controller = new GameController(model, mainForm, renderer, sounds);

        Application.Run(mainForm);
    }
}
