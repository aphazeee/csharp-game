using System.Drawing.Drawing2D;
using Game.Model;

namespace Game.WinForms.View;

/// <summary>
/// Отвечает за отрисовку игрового поля, клеток, игрока, предметов и HUD-подсказок на холсте.
/// </summary>
public sealed class GridRenderer : IDisposable
{
    private readonly Dictionary<string, Image> _sprites = new();
    private readonly Random _shakeRand = new();
    private double _animTime;

    /// <summary>
    /// Инициализирует рендерер и загружает PNG-спрайты из Assets/Sprites.
    /// </summary>
    public GridRenderer()
    {
        LoadSprites();
    }

    /// <summary>
    /// Метод для загрузки PNG-спрайтов из папки Assets/Sprites в словарь _sprites.
    /// </summary>
    private void LoadSprites()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "Assets", "Sprites");
        string[] keys =
        {
            "floor", "wall", "player",
            "player_up", "player_down", "player_left", "player_right",
            "server_ok", "server_attack", "server_lowpower",
            "gate_locked", "gate_open",
            "depot_antivirus", "depot_key", "depot_battery",
            "item_antivirus", "item_key", "item_battery"
        };

        foreach (string key in keys)
        {
            string path = Path.Combine(dir, $"{key}.png");
            if (File.Exists(path))
            {
                try { _sprites[key] = Image.FromFile(path); }

                // Игнорируем ошибки загрузки отдельных спрайтов, чтобы не прерывать работу игры
                catch {  }
            }
        }
    }

    /// <summary>
    /// Метод вызывается для отрисовки игрового поля, клеток, игрока, предметов и HUD-подсказок на холсте.
    /// </summary>
    /// <param name="g">Графический контекст для отрисовки.</param>
    /// <param name="canvasSize">Размер холста.</param>
    /// <param name="model">Модель игры.</param>
    /// <param name="deltaTime">Прошедшее время с последнего кадра.</param>
    public void Render(Graphics g, Size canvasSize, GameModel model, double deltaTime)
    {
        _animTime += deltaTime;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Background);

        var (cellSize, originX, originY) = GetGridMetrics(canvasSize, model.Map);
        if (model.ScreenShakeTimer > 0)
        {
            float amp = (float)(model.ScreenShakeTimer * 22.0);
            originX += (float)(_shakeRand.NextDouble() * 2 - 1) * amp;
            originY += (float)(_shakeRand.NextDouble() * 2 - 1) * amp;
        }

        // Отрисовка клеток.
        for (int x = 0; x < model.Map.Width; x++)
        {
            for (int y = 0; y < model.Map.Height; y++)
            {
                var cell = model.Map.Cells[x, y];
                var rect = new RectangleF(originX + x * cellSize, originY + y * cellSize, cellSize, cellSize);
                DrawCell(g, cell, rect);
            }
        }

        // Отрисовка игрока.
        DrawPlayer(g, model, originX, originY, cellSize);

        // Отрисовка контекстной подсказки.
        if (!string.IsNullOrEmpty(model.FloatingHint) && model.State == GameState.Playing)
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            using var pillBrush = new SolidBrush(Color.FromArgb(215, Theme.HudBg));
            using var borderPen = new Pen(Theme.Player, 1.5f);
            float pw = 360f;
            float ph = 30f;
            float px = (canvasSize.Width - pw) * 0.5f;
            float py = 12f;
            g.FillRectangle(pillBrush, px, py, pw, ph);
            g.DrawRectangle(borderPen, px, py, pw, ph);
            using var txtBrush = new SolidBrush(Theme.TextPrimary);
            g.DrawString(model.FloatingHint, Theme.UiBold, txtBrush, canvasSize.Width * 0.5f, py + 6f, sf);
        }

        // Отрисовка оверлея при паузе, завершении уровня или в главном меню.
        if (model.State != GameState.Playing)
        {
            DrawOverlay(g, canvasSize, model);
        }
    }

    /// <summary>
    /// Метод для определения, какая клетка игрового поля была выбрана пользователем при клике мышью.
    /// </summary>
    /// <param name="clientPoint">Точка клика мыши в координатах клиента.</param>
    /// <param name="canvasSize">Размер холста.</param>
    /// <param name="map">Игровая карта.</param>
    /// <returns>Координаты выбранной клетки или null, если клетка не выбрана.</returns>
    public (int x, int y)? HitTestCell(Point clientPoint, Size canvasSize, GridMap map)
    {
        var (cellSize, originX, originY) = GetGridMetrics(canvasSize, map);
        int gx = (int)Math.Floor((clientPoint.X - originX) / cellSize);
        int gy = (int)Math.Floor((clientPoint.Y - originY) / cellSize);
        return map.IsInBounds(gx, gy) ? (gx, gy) : null;
    }


    /// <summary>
    /// Метод для вычисления размеров клеток и координат начала отрисовки игрового поля на холсте.
    /// </summary>
    /// <param name="canvasSize">Размер холста.</param>
    /// <param name="map">Игровая карта.</param>
    /// <returns>Координаты выбранной клетки или null, если клетка не выбрана.</returns>
    private static (float cellSize, float originX, float originY) GetGridMetrics(Size canvasSize, GridMap map)
    {
        float pad = 22f;
        float availW = Math.Max(100f, canvasSize.Width - pad * 2);
        float availH = Math.Max(100f, canvasSize.Height - pad * 2);
        float cellSize = Math.Min(availW / map.Width, availH / map.Height);
        float originX = (canvasSize.Width - cellSize * map.Width) * 0.5f;
        float originY = (canvasSize.Height - cellSize * map.Height) * 0.5f;
        return (cellSize, originX, originY);
    }

    /// <summary>
    /// Метод для отрисовки клетки игрового поля.
    /// </summary>
    /// <param name="g">Графика для отрисовки.</param>
    /// <param name="cell">Клетка для отрисовки.</param>
    /// <param name="rect">Прямоугольник, определяющий область отрисовки.</param>
    private void DrawCell(Graphics g, Cell cell, RectangleF rect)
    {
        // Основа клетки пола.
        if (_sprites.TryGetValue("floor", out var floorImg))
        {
            g.DrawImage(floorImg, rect);
        }
        else
        {
            using var bg = new SolidBrush(Theme.Background);
            using var pen = new Pen(Theme.GridLine, 1f);
            g.FillRectangle(bg, rect);
            g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
        }

        // Отрисовка содержимого клетки в зависимости от её типа.
        switch (cell.Type)
        {
            case CellType.Wall:
                DrawSpriteOrRect(g, "wall", rect, Theme.WallBase, Theme.WallTop);
                break;

            case CellType.AntivirusDepot:
                DrawSpriteOrRect(g, "depot_antivirus", rect, Theme.HudBg, Theme.Quarantine);
                DrawCellTag(g, rect, "АНТИВИРУС", Theme.Quarantine);
                break;

            case CellType.KeyDepot:
                DrawSpriteOrRect(g, "depot_key", rect, Theme.HudBg, Theme.Warning);
                DrawCellTag(g, rect, "КЛЮЧ", Theme.Warning);
                break;

            case CellType.BatteryDepot:
                DrawSpriteOrRect(g, "depot_battery", rect, Theme.HudBg, Theme.Safe);
                DrawCellTag(g, rect, "ИБП", Theme.Safe);
                break;

            case CellType.GateNode when cell.Gate is not null:
                string gateKey = cell.Gate.IsLocked ? "gate_locked" : "gate_open";
                Color gateColor = cell.Gate.IsLocked ? Theme.Warning : Theme.Safe;
                DrawSpriteOrRect(g, gateKey, rect, Theme.HudBg, gateColor);
                DrawCellTag(g, rect, cell.Gate.IsLocked ? "ЗАКР." : "ОТКР.", gateColor);
                break;

            case CellType.ServerNode when cell.Server is not null:
                DrawServerCell(g, cell.Server, rect);
                break;
        }

        if (cell.FloorItem != ItemType.None)
        {
            var itemRect = new RectangleF(rect.X + rect.Width * 0.2f, rect.Y + rect.Height * 0.2f, rect.Width * 0.6f, rect.Height * 0.6f);
            DrawItem(g, cell.FloorItem, itemRect);
        }
    }

    /// <summary>
    /// Метод для отрисовки клетки сервера.
    /// </summary>
    /// <param name="g">Графика для отрисовки.</param>
    /// <param name="server">Сервер для отрисовки.</param>
    /// <param name="rect">Прямоугольник, определяющий область отрисовки.</param>
    private void DrawServerCell(Graphics g, ServerNode server, RectangleF rect)
    {
        bool blink = Math.Sin(_animTime * 8.0) > 0;
        if (server.State == ServerState.UnderAttack && blink)
        {
            using var alertBg = new SolidBrush(Color.FromArgb(85, Theme.Attack));
            g.FillRectangle(alertBg, rect);
        }
        else if (server.State == ServerState.LowPower && blink)
        {
            using var warnBg = new SolidBrush(Color.FromArgb(75, Theme.Warning));
            g.FillRectangle(warnBg, rect);
        }

        string key = server.State switch
        {
            ServerState.UnderAttack => "server_attack",
            ServerState.LowPower => "server_lowpower",
            _ => "server_ok"
        };
        Color border = server.State switch
        {
            ServerState.UnderAttack => Theme.Attack,
            ServerState.LowPower => Theme.Warning,
            ServerState.Isolated => Theme.Quarantine,
            _ => Theme.Safe
        };

        DrawSpriteOrRect(g, key, rect, Theme.HudBg, border);

        if (server.State == ServerState.Isolated)
        {
            using var shieldPen = new Pen(Theme.Quarantine, 3f);
            g.DrawRectangle(shieldPen, rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8);
        }

        string badge = server.State switch
        {
            ServerState.UnderAttack => "АТАКА!",
            ServerState.LowPower => "ПИТАНИЕ!",
            ServerState.Isolated => "ОК",
            _ => server.Name
        };
        DrawCellTag(g, rect, badge, border);
    }

    /// <summary>
    /// Метод для отрисовки игрока.
    /// </summary>
    /// <param name="g">Графика для отрисовки.</param>
    /// <param name="model">Модель игры.</param>
    /// <param name="originX">Начальная координата X.</param>
    /// <param name="originY">Начальная координата Y.</param>
    /// <param name="cellSize">Размер клетки.</param>
    private void DrawPlayer(Graphics g, GameModel model, float originX, float originY, float cellSize)
    {
        var rect = new RectangleF(originX + model.PlayerX * cellSize, originY + model.PlayerY * cellSize, cellSize, cellSize);

        // Подсветка клетки перед игроком.
        (int dx, int dy) = model.FacingDirection switch
        {
            Direction.Up => (0, -1),
            Direction.Down => (0, 1),
            Direction.Left => (-1, 0),
            Direction.Right => (1, 0),
            _ => (0, 0)
        };
        if (model.Map.IsInBounds(model.PlayerX + dx, model.PlayerY + dy))
        {
            var targetRect = new RectangleF(
                originX + (model.PlayerX + dx) * cellSize + 3,
                originY + (model.PlayerY + dy) * cellSize + 3,
                cellSize - 6, cellSize - 6);
            using var reachPen = new Pen(Color.FromArgb(115, Theme.Player), 2f) { DashStyle = DashStyle.Dash };
            g.DrawRectangle(reachPen, targetRect.X, targetRect.Y, targetRect.Width, targetRect.Height);
        }

        string dirKey = model.FacingDirection switch
        {
            Direction.Up => "player_up",
            Direction.Down => "player_down",
            Direction.Left => "player_left",
            _ => "player_right"
        };

        if (_sprites.TryGetValue(dirKey, out var img))
        {
            g.DrawImage(img, rect);
        }

        // Переносимый предмет перед руками игрока.
        if (model.CarriedItem != ItemType.None)
        {
            float s = cellSize * 0.42f;
            float cx = rect.X + (rect.Width - s) * 0.5f;
            float cy = rect.Y + (rect.Height - s) * 0.5f;
            float handOffset = cellSize * 0.34f;
            var itemRect = model.FacingDirection switch
            {
                Direction.Up => new RectangleF(cx, cy - handOffset, s, s),
                Direction.Down => new RectangleF(cx, cy + handOffset, s, s),
                Direction.Left => new RectangleF(cx - handOffset, cy, s, s),
                _ => new RectangleF(cx + handOffset, cy, s, s)
            };
            DrawItem(g, model.CarriedItem, itemRect);
        }
    }

    /// <summary>
    /// Метод для отрисовки предмета.
    /// </summary>
    /// <param name="g">Графика для отрисовки.</param>
    /// <param name="item">Тип предмета.</param>
    /// <param name="rect">Прямоугольник, определяющий область отрисовки.</param>
    private void DrawItem(Graphics g, ItemType item, RectangleF rect)
    {
        string key = item switch
        {
            ItemType.Antivirus => "item_antivirus",
            ItemType.CryptoKey => "item_key",
            ItemType.Battery => "item_battery",
            _ => ""
        };
        Color fallback = item switch
        {
            ItemType.Antivirus => Theme.Quarantine,
            ItemType.CryptoKey => Theme.Warning,
            ItemType.Battery => Theme.Safe,
            _ => Theme.TextPrimary
        };

        if (!string.IsNullOrEmpty(key) && _sprites.TryGetValue(key, out var img))
        {
            g.DrawImage(img, rect);
        }
        else
        {
            using var b = new SolidBrush(fallback);
            g.FillEllipse(b, rect);
        }
    }

    private void DrawSpriteOrRect(Graphics g, string spriteKey, RectangleF rect, Color fill, Color border)
    {
        if (_sprites.TryGetValue(spriteKey, out var img))
        {
            g.DrawImage(img, rect);
        }
        else
        {
            using var b = new SolidBrush(fill);
            using var p = new Pen(border, 2f);
            g.FillRectangle(b, rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8);
            g.DrawRectangle(p, rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8);
        }
    }

    private static void DrawCellTag(Graphics g, RectangleF rect, string text, Color color)
    {
        var sf = new StringFormat { Alignment = StringAlignment.Center };
        using var bg = new SolidBrush(Color.FromArgb(190, Theme.Background));
        using var brush = new SolidBrush(color);
        var tagRect = new RectangleF(rect.X + 2, rect.Bottom - 16, rect.Width - 4, 14);
        g.FillRectangle(bg, tagRect);
        g.DrawString(text, Theme.MonoSmall, brush, rect.X + rect.Width * 0.5f, rect.Bottom - 16, sf);
    }

    private void DrawOverlay(Graphics g, Size size, GameModel model)
    {
        using var dim = new SolidBrush(Color.FromArgb(195, 10, 14, 22));
        g.FillRectangle(dim, 0, 0, size.Width, size.Height);

        if (model.State == GameState.MainMenu)
        {
            DrawMainMenuTutorial(g, size);
            return;
        }

        float w = Math.Min(540f, size.Width - 48f);
        float h = 215f;
        float x = (size.Width - w) * 0.5f;
        float y = (size.Height - h) * 0.5f;

        using var box = new SolidBrush(Theme.HudBg);
        using var border = new Pen(Theme.GridLine, 1f);
        g.FillRectangle(box, x, y, w, h);
        g.DrawRectangle(border, x, y, w, h);

        (string title, string body, Color accent) = model.State switch
        {
            GameState.Paused => (
                "ПАУЗА",
                "Игра приостановлена. Нажмите [P] или [Esc], чтобы продолжить, [Ctrl+R] — перезапустить уровень, [Q] — выйти из игры.",
                Theme.Warning),
            GameState.LevelCleared => (
                $"УРОВЕНЬ {model.LevelNumber} ПРОЙДЕН!",
                $"Стабильность: {model.Stability:0}% | Счёт: {model.Score}\n\nНажмите [Enter] / [Space] или кликните для следующего уровня.",
                Theme.Safe),
            GameState.LevelFailed => (
                $"СБОЙ НА УРОВНЕ {model.LevelNumber}",
                "Стабильность упала до 0% или вышло время.\nПрогресс других уровней сохранён.\n\nНажмите [Ctrl+R] или кликните для мгновенного повтора.",
                Theme.Attack),
            GameState.AllLevelsCleared => (
                "ИГРА УСПЕШНО ЗАВЕРШЕНА!",
                $"Все 5 уровней пройдены!\nИтоговый счёт: {model.Score}\n\nНажмите [Ctrl+R] для повтора.",
                Theme.Safe),
            _ => ("", "", Theme.TextPrimary)
        };

        var sf = new StringFormat { Alignment = StringAlignment.Center };
        using var tBrush = new SolidBrush(accent);
        using var bBrush = new SolidBrush(Theme.TextPrimary);

        g.DrawString(title, Theme.UiBold, tBrush, size.Width * 0.5f, y + 26f, sf);
        g.DrawString(body, Theme.UiRegular, bBrush, new RectangleF(x + 20f, y + 74f, w - 40f, 125f), sf);
    }

    private void DrawMainMenuTutorial(Graphics g, Size size)
    {
        float w = Math.Min(620f, size.Width - 40f);
        float h = 300f;
        float x = (size.Width - w) * 0.5f;
        float y = (size.Height - h) * 0.5f;

        using var box = new SolidBrush(Theme.HudBg);
        using var border = new Pen(Theme.GridLine, 1f);
        g.FillRectangle(box, x, y, w, h);
        g.DrawRectangle(border, x, y, w, h);

        using var tBrush = new SolidBrush(Theme.TextPrimary);
        using var txtBrush = new SolidBrush(Theme.TextPrimary);
        using var subBrush = new SolidBrush(Theme.TextSecondary);

        g.DrawString("ИГРОВОЕ РУКОВОДСТВО", Theme.UiBold, tBrush, x + 24f, y + 22f);
        g.DrawString("Управление", Theme.UiBold, subBrush, x + 24f, y + 58f);

        string controls =
            "WASD / стрелки / клик — движение\n" +
            "E / Space — взять или применить предмет\n" +
            "Shift + WASD — повернуться на месте\n" +
            "Ctrl + R — повторить уровень    1–5 — выбрать уровень\n" +
            "P / Esc — пауза    M — звук";
        g.DrawString(controls, Theme.UiRegular, txtBrush, new RectangleF(x + 24f, y + 84f, w - 48f, 125f));

        var btnRect = new RectangleF(x + 24f, y + 232f, w - 48f, 32f);
        using var btnBrush = new SolidBrush(Theme.Background);
        using var btnPen = new Pen(Theme.GridLine, 1f);
        g.FillRectangle(btnBrush, btnRect);
        g.DrawRectangle(btnPen, btnRect.X, btnRect.Y, btnRect.Width, btnRect.Height);
        g.DrawString("Начать игру: Enter / Space / клик", Theme.UiRegular, tBrush, btnRect, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
    }

    /// <summary>Освобождает загруженные изображения спрайтов.</summary>
    public void Dispose()
    {
        foreach (var img in _sprites.Values)
            img.Dispose();
        _sprites.Clear();
    }
}
