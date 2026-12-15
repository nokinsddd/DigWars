using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Tech;
using UnityEngine;
using EntityId = PvpRts.Core.Sim.EntityId;

namespace PvpRts.Game.Terrain
{
    /// Текстовая консоль разработчика: открывается по ` (~), принимает команды
    /// для быстрого ручного тестирования и хранит историю вывода и ввода.
    public sealed class SimulationDevConsole
    {
        public const int MaxOutputLines = 200;
        public const int VisibleLineCount = 15;
        public const int MaxCommandHistory = 50;
        public const int MaxInputLength = 180;
        private const int MaxResourceValue = 999999;
        private const int MaxSpawnCount = 50;

        private static readonly Dictionary<string, string> UnitAliases =
            BuildUnitAliases();
        private static readonly Dictionary<string, string> BuildingAliases =
            BuildBuildingAliases();

        private readonly SimulationSandboxController _controller;
        private readonly List<string> _lines = new List<string>(MaxOutputLines);
        private readonly List<string> _history = new List<string>(MaxCommandHistory);
        private readonly StringBuilder _input = new StringBuilder(64);
        private int _historyCursor = -1;
        private string _historyDraft = string.Empty;
        private int _scrollLines;
        private bool _isOpen;
        private int _version;

        public bool IsOpen
        {
            get { return _isOpen; }
        }

        public int Version
        {
            get { return _version; }
        }

        public string InputText
        {
            get { return _input.ToString(); }
        }

        public int LineCount
        {
            get { return _lines.Count; }
        }

        public bool IsScrolledBack
        {
            get { return _scrollLines > 0; }
        }

        public string VisibleOutput
        {
            get
            {
                int total = _lines.Count;
                if (total == 0)
                {
                    return string.Empty;
                }

                int maxOffset = Math.Max(0, total - VisibleLineCount);
                int offset = Math.Clamp(_scrollLines, 0, maxOffset);
                int end = total - offset;
                int start = Math.Max(0, end - VisibleLineCount);
                var builder = new StringBuilder();
                for (int i = start; i < end; i++)
                {
                    if (i > start)
                    {
                        builder.Append('\n');
                    }

                    builder.Append(_lines[i]);
                }

                return builder.ToString();
            }
        }

        public SimulationDevConsole(SimulationSandboxController controller)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
            _lines.Add("Developer console ready. Type 'help' for commands; '~' closes.");
        }

        public void Open()
        {
            if (_isOpen)
            {
                return;
            }

            _isOpen = true;
            _scrollLines = 0;
            Touch();
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            Touch();
        }

        public void Toggle()
        {
            if (_isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void InsertChar(char character)
        {
            if (!_isOpen
                || character < ' '
                || character == '`'
                || character == '~')
            {
                return;
            }

            if (_input.Length >= MaxInputLength)
            {
                return;
            }

            _input.Append(character);
            Touch();
        }

        public void Backspace()
        {
            if (!_isOpen || _input.Length == 0)
            {
                return;
            }

            _input.Length--;
            Touch();
        }

        public void Submit()
        {
            if (!_isOpen)
            {
                return;
            }

            string line = _input.ToString().Trim();
            _input.Length = 0;
            _historyCursor = -1;
            _historyDraft = string.Empty;
            _scrollLines = 0;

            if (line.Length == 0)
            {
                Touch();
                return;
            }

            AddHistory(line);
            ExecuteAndEcho(line);
        }

        public void HistoryPrevious()
        {
            if (!_isOpen || _history.Count == 0)
            {
                return;
            }

            if (_historyCursor < 0)
            {
                _historyDraft = _input.ToString();
                _historyCursor = _history.Count - 1;
            }
            else if (_historyCursor > 0)
            {
                _historyCursor--;
            }

            SetInput(_history[_historyCursor]);
        }

        public void HistoryNext()
        {
            if (!_isOpen || _historyCursor < 0)
            {
                return;
            }

            if (_historyCursor < _history.Count - 1)
            {
                _historyCursor++;
                SetInput(_history[_historyCursor]);
                return;
            }

            _historyCursor = -1;
            SetInput(_historyDraft);
            _historyDraft = string.Empty;
        }

        public void Scroll(int lines)
        {
            if (!_isOpen || lines == 0)
            {
                return;
            }

            int maxOffset = Math.Max(0, _lines.Count - VisibleLineCount);
            int next = Math.Clamp(_scrollLines + lines, 0, maxOffset);
            if (next == _scrollLines)
            {
                return;
            }

            _scrollLines = next;
            Touch();
        }

        public void Clear()
        {
            _lines.Clear();
            _scrollLines = 0;
            Touch();
        }

        /// Выполняет команду без ввода в строку консоли. Возвращает текст результата.
        public string Execute(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return string.Empty;
            }

            _scrollLines = 0;
            string trimmed = line.Trim();
            string result = ExecuteAndEcho(trimmed);
            return result;
        }

        private string ExecuteAndEcho(string line)
        {
            AddRawLine("> " + line);
            string[] tokens = Tokenize(line);
            if (tokens.Length == 0)
            {
                Touch();
                return string.Empty;
            }

            string name = tokens[0].ToLowerInvariant();
            var arguments = new string[tokens.Length - 1];
            Array.Copy(tokens, 1, arguments, 0, arguments.Length);

            string result;
            try
            {
                result = Dispatch(name, arguments);
            }
            catch (Exception exception)
            {
                result = "ERROR: " + exception.Message;
            }

            if (!string.IsNullOrEmpty(result))
            {
                AddMultiline(result);
            }

            Touch();
            LogCommand(line, result);
            return result;
        }

        private string Dispatch(string name, string[] args)
        {
            switch (name)
            {
                case "help":
                case "?":
                    return HandleHelp(args);
                case "clear":
                case "cls":
                    _lines.Clear();
                    _scrollLines = 0;
                    return string.Empty;
                case "status":
                case "info":
                    return HandleStatus();
                case "gold":
                    return HandleResource(args, ResourceType.Gold);
                case "metal":
                    return HandleResource(args, ResourceType.Metal);
                case "resources":
                case "res":
                    return HandleResources(args);
                case "spawn":
                    return HandleSpawn(args, false);
                case "spawnat":
                    return HandleSpawn(args, true);
                case "building":
                case "place":
                    return HandleBuilding(args);
                case "instant":
                case "finish":
                    return HandleInstant(args);
                case "research":
                case "tech":
                case "unlock":
                    return HandleResearch(args);
                case "techs":
                    return ListTechs();
                case "units":
                    return ListUnits();
                case "buildings":
                    return ListBuildings();
                case "reveal":
                case "explore":
                    return HandleReveal(args);
                case "allvision":
                    return HandleAllVision(args);
                case "speed":
                    return HandleSpeed(args);
                case "pause":
                    return HandlePause();
                case "step":
                    return HandleStep(args);
                case "tp":
                case "focus":
                    return HandleTeleport(args);
                case "zoom":
                    return HandleZoom(args);
                case "damage":
                    return HandleDamage(args);
                case "kill":
                case "destroy":
                    return HandleKill(args);
                case "win":
                    return HandleWin();
                case "lose":
                    return HandleLose();
                default:
                    return "ERROR: unknown command '" + name + "'. Type 'help'.";
            }
        }

        private string HandleHelp(string[] args)
        {
            if (args.Length > 0)
            {
                string topic = NormalizeKey(JoinTokens(args, 0, args.Length));
                switch (topic)
                {
                    case "gold":
                    case "metal":
                        return "Usage: gold|metal <amount> [pN] | gold|metal set <value> [pN]\n"
                            + "Adds (negative subtracts) or sets the resource for active player (default P1).";
                    case "resources":
                    case "res":
                        return "Usage: resources <gold> <metal> [pN] — sets both resources exactly.";
                    case "spawn":
                        return "Usage: spawn <unit> [count] [pN]\n"
                            + "Spawns up to " + MaxSpawnCount + " finished units near the player's main base. Free.\n"
                            + "Examples: spawn infantry 5 | spawn steam_walker 2 p2 | spawn miner 10";
                    case "spawnat":
                        return "Usage: spawnat <unit> <x> <y> [count] [pN]\n"
                            + "Spawns units at/near cell (x,y); finds the nearest free cell if occupied.";
                    case "building":
                    case "place":
                        return "Usage: building <name> [pN] [x y]\n"
                            + "Places a finished building for free. Without x y finds a free footprint near the base.\n"
                            + "Examples: building generator | building barracks p2 | building hangar 60 64";
                    case "instant":
                    case "finish":
                        return "Usage: instant [pN] — completes all unfinished buildings of the player.";
                    case "research":
                    case "tech":
                    case "unlock":
                        return "Usage: research <tech|all|list> [pN]\n"
                            + "Instantly unlocks a technology with its prerequisites and applies effects for free.\n"
                            + "Examples: research steam_walker | research all p2 | research list";
                    case "reveal":
                    case "explore":
                        return "Usage: reveal [pN] — marks the whole map as explored for the player.";
                    case "allvision":
                        return "Usage: allvision [on|off] [pN]\n"
                            + "Toggles all-vision (fog of war disabled) for the active player.\n"
                            + "ON shows the whole map, terrain and all enemies regardless of sight; OFF restores normal fog.";
                    case "speed":
                        return "Usage: speed [0.25-8] — show or set simulation speed (Time.timeScale).";
                    case "pause":
                        return "Usage: pause — toggle simulation pause (manual testing with 'step').";
                    case "step":
                        return "Usage: step [ticks] — advance N simulation ticks manually (default 1, max 2000).";
                    case "tp":
                    case "focus":
                        return "Usage: tp <x> <y> | tp base | tp selected — move camera ground focus.";
                    case "zoom":
                        return "Usage: zoom <size> — set orthographic camera size (15-1200).";
                    case "damage":
                        return "Usage: damage <amount> — damage selected units/buildings.";
                    case "kill":
                    case "destroy":
                        return "Usage: kill [selected|enemies|units]\n"
                            + "  selected — destroy currently selected entities\n"
                            + "  enemies — destroy all enemy units and buildings (enemy base ends match)\n"
                            + "  units — destroy all units on the map (buildings stay)";
                    case "win":
                    case "lose":
                        return "Usage: win | lose — end the match immediately.";
                    case "status":
                    case "info":
                        return "Usage: status — tick, speed, pause and per-player economy summary.";
                    case "clear":
                    case "cls":
                        return "Usage: clear — clear console output.";
                    case "units":
                    case "buildings":
                    case "techs":
                        return "Usage: " + topic + " — list available ids for commands.";
                    default:
                        return "No detailed help for '" + topic + "'. Type 'help'.";
                }
            }

            return "Developer console commands:\n"
                + "  help [cmd]                       this help / detailed usage\n"
                + "  clear                            clear output (also 'cls')\n"
                + "  status                           tick, speed, resources, energy, units\n"
                + "  gold|metal <amount> [pN]         add resource (negative subtracts)\n"
                + "  gold|metal set <value> [pN]      set resource exactly\n"
                + "  resources <gold> <metal> [pN]    set both resources exactly\n"
                + "  spawn <unit> [count] [pN]        spawn units near player's base (free)\n"
                + "  spawnat <unit> <x> <y> [count] [pN]  spawn units at a cell\n"
                + "  building <name> [pN] [x y]      place a finished building (free)\n"
                + "  instant [pN]                     finish all unfinished buildings\n"
                + "  research <tech|all|list> [pN]   unlock tech (auto prerequisites, free)\n"
                + "  reveal [pN]                      reveal the whole map for player\n"
                + "  allvision [on|off] [pN]          toggle fog of war off/on for player\n"
                + "  speed [0.25-8]                   show/set simulation speed\n"
                + "  pause                            toggle pause; 'step' advances manually\n"
                + "  step [ticks]                     advance N simulation ticks manually\n"
                + "  tp <x> <y> | tp base | tp selected   move camera focus\n"
                + "  zoom <size>                      set camera orthographic size\n"
                + "  damage <amount>                  damage selected entities\n"
                + "  kill [selected|enemies|units]    destroy selected / enemies / all units\n"
                + "  win | lose                       end match immediately\n"
                + "  units | buildings | techs        list ids and short names\n"
                + "P1..P4 select player; default is active player P1. PgUp/PgDn scroll output.";
        }

        private string HandleStatus()
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            World world = _controller.World;
            var builder = new StringBuilder();
            string matchState = world.IsMatchOver
                ? "over (winner P" + (world.WinnerPlayer + 1) + ")"
                : _controller.IsMatchStarted ? "running" : "not started";
            builder.Append("Tick ")
                .Append(world.Tick)
                .Append(" (")
                .Append((world.Tick * SimulationTime.TickSeconds).ToString("0.0", CultureInfo.InvariantCulture))
                .Append("s) | speed ")
                .Append(FormatFloat(Time.timeScale))
                .Append("x | paused ")
                .Append(_controller.DevIsPaused ? "yes" : "no")
                .Append(" | match ")
                .Append(matchState);

            for (int i = 0; i < _controller.DevPlayerCount; i++)
            {
                builder.Append("\nP")
                    .Append(i + 1)
                    .Append(": gold ")
                    .Append(world.GetResource(i, ResourceType.Gold))
                    .Append(" metal ")
                    .Append(world.GetResource(i, ResourceType.Metal))
                    .Append(" | energy ")
                    .Append(_controller.GetEnergyProduction(i))
                    .Append('/')
                    .Append(_controller.GetEnergyConsumption(i));
                if (!_controller.IsEnergyPowered(i))
                {
                    builder.Append(" DEFICIT");
                }

                builder.Append(" | units ")
                    .Append(world.CountUnits(i))
                    .Append(" | buildings ")
                    .Append(world.CountBuildings(i));
                if (_controller.Fog != null
                    && _controller.Fog.IsVisionDisabled(i))
                {
                    builder.Append(" | allvision ON");
                }
            }

            return builder.ToString();
        }

        private string HandleResource(string[] args, ResourceType type)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (args.Length == 0)
            {
                return "ERROR: usage: " + (type == ResourceType.Gold ? "gold" : "metal")
                    + " <amount> [pN] | ... set <value> [pN]";
            }

            bool setMode = string.Equals(args[0], "set", StringComparison.OrdinalIgnoreCase);
            int index = setMode ? 1 : 0;
            if (index >= args.Length)
            {
                return "ERROR: missing resource value.";
            }

            if (!int.TryParse(args[index], out int value))
            {
                return "ERROR: '" + args[index] + "' is not an integer.";
            }

            int player = _controller.ActiveOwnerPlayer;
            int playerIndex = index + 1;
            if (playerIndex < args.Length)
            {
                if (!TryParsePlayerToken(args[playerIndex], true, out player))
                {
                    return "ERROR: invalid player '" + args[playerIndex] + "'. Use p1..p4.";
                }

                if (playerIndex + 1 < args.Length)
                {
                    return "ERROR: too many arguments.";
                }
            }

            error = ValidatePlayer(player);
            if (error != null)
            {
                return error;
            }

            int current = _controller.World.GetResource(player, type);
            int target;
            string label = type == ResourceType.Gold ? "gold" : "metal";
            if (setMode)
            {
                target = Math.Clamp(value, 0, MaxResourceValue);
            }
            else
            {
                long sum = (long)current + value;
                target = (int)Math.Clamp(sum, 0L, MaxResourceValue);
            }

            SetResourceExact(player, type, target);
            return "P" + (player + 1) + " " + label + ": " + current + " -> " + target
                + " (" + (target - current).ToString("+0;-0;0", CultureInfo.InvariantCulture) + ")";
        }

        private string HandleResources(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (args.Length < 2
                || !int.TryParse(args[0], out int gold)
                || !int.TryParse(args[1], out int metal))
            {
                return "ERROR: usage: resources <gold> <metal> [pN]";
            }

            int player = _controller.ActiveOwnerPlayer;
            if (args.Length > 2)
            {
                if (!TryParsePlayerToken(args[2], true, out player))
                {
                    return "ERROR: invalid player '" + args[2] + "'. Use p1..p4.";
                }

                if (args.Length > 3)
                {
                    return "ERROR: too many arguments.";
                }
            }

            error = ValidatePlayer(player);
            if (error != null)
            {
                return error;
            }

            int targetGold = Math.Clamp(gold, 0, MaxResourceValue);
            int targetMetal = Math.Clamp(metal, 0, MaxResourceValue);
            SetResourceExact(player, ResourceType.Gold, targetGold);
            SetResourceExact(player, ResourceType.Metal, targetMetal);
            return "P" + (player + 1) + " resources set: " + targetGold
                + "g / " + targetMetal + "m";
        }

        private string HandleSpawn(string[] args, bool atCell)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (args.Length == 0)
            {
                return "ERROR: usage: " + (atCell
                    ? "spawnat <unit> <x> <y> [count] [pN]"
                    : "spawn <unit> [count] [pN]");
            }

            if (!TryResolveUnitPrefix(args, out string unitId, out int consumed))
            {
                return "ERROR: unknown unit '" + args[0] + "'. Type 'units' for the list.";
            }

            int argIndex = consumed;
            int preferredX = 0;
            int preferredY = 0;
            if (atCell)
            {
                if (argIndex + 1 >= args.Length
                    || !int.TryParse(args[argIndex], out preferredX)
                    || !int.TryParse(args[argIndex + 1], out preferredY))
                {
                    return "ERROR: usage: spawnat <unit> <x> <y> [count] [pN]";
                }

                if (!_controller.Grid.InBounds(preferredX, preferredY))
                {
                    return "ERROR: cell (" + preferredX + ", " + preferredY
                        + ") is outside the map.";
                }

                argIndex += 2;
            }

            int count = 1;
            int player = _controller.ActiveOwnerPlayer;
            bool hasCount = false;
            bool hasPlayer = false;
            for (int i = argIndex; i < args.Length; i++)
            {
                if (TryParsePlayerToken(args[i], false, out int parsedPlayer))
                {
                    if (hasPlayer)
                    {
                        return "ERROR: player specified twice.";
                    }

                    hasPlayer = true;
                    player = parsedPlayer;
                    continue;
                }

                if (int.TryParse(args[i], out int parsedCount))
                {
                    if (hasCount)
                    {
                        return "ERROR: count specified twice.";
                    }

                    hasCount = true;
                    if (parsedCount < 1 || parsedCount > MaxSpawnCount)
                    {
                        return "ERROR: count must be between 1 and " + MaxSpawnCount + ".";
                    }

                    count = parsedCount;
                    continue;
                }

                return "ERROR: unexpected argument '" + args[i] + "'.";
            }

            error = ValidatePlayer(player);
            if (error != null)
            {
                return error;
            }

            if (!atCell
                && !_controller.DevTryGetPlayerAnchorCell(
                    player,
                    out preferredX,
                    out preferredY))
            {
                return "ERROR: no base or spawn anchor for P" + (player + 1) + ".";
            }

            int spawned = 0;
            int lastX = preferredX;
            int lastY = preferredY;
            for (int i = 0; i < count; i++)
            {
                if (!_controller.DevTrySpawnUnit(
                        unitId,
                        player,
                        preferredX,
                        preferredY,
                        atCell ? 6 : 12,
                        out _,
                        out int cellX,
                        out int cellY))
                {
                    break;
                }

                spawned++;
                lastX = cellX;
                lastY = cellY;
            }

            if (spawned == 0)
            {
                return "ERROR: no free cell to spawn " + DisplayUnitName(unitId)
                    + " near (" + preferredX + ", " + preferredY + ").";
            }

            string name = DisplayUnitName(unitId);
            if (spawned < count)
            {
                return "Spawned " + spawned + "/" + count + " x " + name
                    + " for P" + (player + 1) + " near (" + preferredX + ", "
                    + preferredY + "); last at (" + lastX + ", " + lastY
                    + "), no more free cells.";
            }

            return "Spawned " + spawned + " x " + name + " for P" + (player + 1)
                + " at (" + lastX + ", " + lastY + ").";
        }

        private string HandleBuilding(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (args.Length == 0)
            {
                return "ERROR: usage: building <name> [pN] [x y]";
            }

            if (!TryResolveBuildingPrefix(args, out string buildingId, out int consumed))
            {
                return "ERROR: unknown building '" + args[0] + "'. Type 'buildings' for the list.";
            }

            int player = _controller.ActiveOwnerPlayer;
            bool hasPlayer = false;
            int x = 0;
            int y = 0;
            int coordinateCount = 0;
            for (int i = consumed; i < args.Length; i++)
            {
                string token = args[i];
                if (!hasPlayer && TryParsePlayerToken(token, false, out int parsedPlayer))
                {
                    hasPlayer = true;
                    player = parsedPlayer;
                    continue;
                }

                if (int.TryParse(token, out int coordinate))
                {
                    if (coordinateCount == 0)
                    {
                        x = coordinate;
                    }
                    else if (coordinateCount == 1)
                    {
                        y = coordinate;
                    }
                    else
                    {
                        return "ERROR: too many coordinates; usage: building <name> [pN] [x y]";
                    }

                    coordinateCount++;
                    continue;
                }

                return "ERROR: unexpected argument '" + token + "'.";
            }

            error = ValidatePlayer(player);
            if (error != null)
            {
                return error;
            }

            BuildingDefinition definition = _controller.DevBuildingCatalog.Get(buildingId);
            if (coordinateCount == 1)
            {
                return "ERROR: specify both x and y coordinates.";
            }

            if (coordinateCount == 0)
            {
                if (!_controller.DevTryGetPlayerAnchorCell(
                        player,
                        out int anchorX,
                        out int anchorY)
                    || !_controller.DevTryFindBuildingCell(
                        definition,
                        anchorX,
                        anchorY,
                        18,
                        out x,
                        out y))
                {
                    return "ERROR: no free footprint near P" + (player + 1)
                        + " base. Specify x y explicitly.";
                }
            }
            else if (!_controller.Grid.InBounds(x, y)
                || !_controller.DevIsFootprintFree(definition, x, y))
            {
                return "ERROR: cannot place " + DisplayBuildingName(buildingId)
                    + " at (" + x + ", " + y
                    + "): footprint blocked, occupied or not walkable.";
            }

            EntityId id = _controller.DevCreateBuilding(buildingId, player, x, y);
            if (!id.IsValid)
            {
                return "ERROR: failed to create " + DisplayBuildingName(buildingId)
                    + " at (" + x + ", " + y + ").";
            }

            return "Placed " + DisplayBuildingName(buildingId) + " (" + id.Index
                + ") for P" + (player + 1) + " at (" + x + ", " + y
                + ") — instant, free.";
        }

        private string HandleInstant(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            int player = _controller.ActiveOwnerPlayer;
            if (args.Length > 0)
            {
                if (!TryParsePlayerToken(args[0], true, out player))
                {
                    return "ERROR: invalid player '" + args[0] + "'. Use p1..p4.";
                }

                if (args.Length > 1)
                {
                    return "ERROR: usage: instant [pN]";
                }
            }

            error = ValidatePlayer(player);
            if (error != null)
            {
                return error;
            }

            int completed = _controller.DevCompleteBuildings(player);
            if (completed == 0)
            {
                return "No unfinished buildings for P" + (player + 1) + ".";
            }

            return "Completed " + completed + " building(s) for P" + (player + 1) + ".";
        }

        private string HandleResearch(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (args.Length == 0)
            {
                return "ERROR: usage: research <tech|all|list> [pN]";
            }

            var words = new List<string>(args);
            int player = _controller.ActiveOwnerPlayer;
            if (words.Count > 1
                && TryParsePlayerToken(words[words.Count - 1], true, out int parsedPlayer))
            {
                player = parsedPlayer;
                words.RemoveAt(words.Count - 1);
            }

            error = ValidatePlayer(player);
            if (error != null)
            {
                return error;
            }

            if (words.Count == 0)
            {
                return "ERROR: usage: research <tech|all|list> [pN]";
            }

            string phrase = string.Join(" ", words);
            string key = NormalizeKey(phrase);
            if (key == "list")
            {
                return ListTechs();
            }

            TechCatalog catalog = _controller.TechCatalog;
            if (key == "all")
            {
                var visited = new bool[catalog.Count];
                var unlocked = new List<string>();
                for (int i = 0; i < catalog.Count; i++)
                {
                    UnlockTechRecursive(player, i, visited, unlocked);
                }

                int total = 0;
                for (int i = 0; i < catalog.Count; i++)
                {
                    if (_controller.Research.IsResearched(player, i))
                    {
                        total++;
                    }
                }

                if (unlocked.Count == 0)
                {
                    return "All " + total + " technologies are already researched for P"
                        + (player + 1) + ".";
                }

                return "Unlocked " + unlocked.Count + " technologies for P"
                    + (player + 1) + " (" + total + "/" + catalog.Count
                    + " total): " + string.Join(", ", unlocked);
            }

            int techIndex = ResolveTechIndex(phrase);
            if (techIndex < 0)
            {
                return "ERROR: unknown technology '" + phrase
                    + "'. Use 'techs' or 'research list'.";
            }

            var recursionVisited = new bool[catalog.Count];
            var names = new List<string>();
            UnlockTechRecursive(player, techIndex, recursionVisited, names);
            if (names.Count == 0)
            {
                return "Already researched: " + catalog.Get(techIndex).DisplayName
                    + " (P" + (player + 1) + ").";
            }

            string targetName = catalog.Get(techIndex).DisplayName;
            if (names.Count == 1)
            {
                return "Unlocked " + targetName + " for P" + (player + 1) + ".";
            }

            return "Unlocked " + targetName + " for P" + (player + 1)
                + " (+" + (names.Count - 1) + " prerequisite(s)): "
                + string.Join(", ", names);
        }

        private void UnlockTechRecursive(
            int player,
            int techIndex,
            bool[] visited,
            List<string> unlockedNames)
        {
            TechCatalog catalog = _controller.TechCatalog;
            if (techIndex < 0 || techIndex >= catalog.Count || visited[techIndex])
            {
                return;
            }

            visited[techIndex] = true;
            TechDefinition definition = catalog.Get(techIndex);
            for (int i = 0; i < definition.Prerequisites.Length; i++)
            {
                UnlockTechRecursive(
                    player,
                    definition.Prerequisites[i],
                    visited,
                    unlockedNames);
            }

            if (!_controller.Research.IsResearched(player, techIndex)
                && _controller.Research.UnlockInstantly(
                    _controller.World,
                    player,
                    techIndex))
            {
                unlockedNames.Add(definition.DisplayName);
            }
        }

        private string HandleReveal(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            int player = _controller.ActiveOwnerPlayer;
            if (args.Length > 0)
            {
                if (!TryParsePlayerToken(args[0], true, out player))
                {
                    return "ERROR: invalid player '" + args[0] + "'. Use p1..p4.";
                }

                if (args.Length > 1)
                {
                    return "ERROR: usage: reveal [pN]";
                }
            }

            error = ValidatePlayer(player);
            if (error != null)
            {
                return error;
            }

            int changed = _controller.DevRevealAll(player);
            return "Revealed map for P" + (player + 1) + " (" + changed
                + " new cells explored).";
        }

        private string HandleAllVision(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (_controller.Fog == null)
            {
                return "ERROR: fog of war is unavailable.";
            }

            bool setMode = false;
            bool target = false;
            int player = _controller.ActiveOwnerPlayer;
            bool hasPlayer = false;
            int index = 0;
            if (args.Length > 0)
            {
                string first = args[0].ToLowerInvariant();
                if (TryParsePlayerToken(args[0], true, out int onlyPlayer))
                {
                    player = onlyPlayer;
                    hasPlayer = true;
                    index = 1;
                }
                else if (first == "on" || first == "true" || first == "1")
                {
                    setMode = true;
                    target = true;
                    index = 1;
                }
                else if (first == "off" || first == "false" || first == "0")
                {
                    setMode = true;
                    target = false;
                    index = 1;
                }
                else
                {
                    return "ERROR: usage: allvision [on|off] [pN]";
                }
            }

            if (index < args.Length)
            {
                if (hasPlayer
                    || !TryParsePlayerToken(args[index], true, out int parsedPlayer))
                {
                    return "ERROR: usage: allvision [on|off] [pN]";
                }

                player = parsedPlayer;
                index++;
            }

            if (index < args.Length)
            {
                return "ERROR: usage: allvision [on|off] [pN]";
            }

            error = ValidatePlayer(player);
            if (error != null)
            {
                return error;
            }

            bool current = _controller.Fog.IsVisionDisabled(player);
            bool next = setMode ? target : !current;
            bool changed = _controller.Fog.SetVisionDisabled(player, next);
            if (next)
            {
                return changed
                    ? "All-vision ON for P" + (player + 1)
                        + " — fog of war disabled; whole map and enemies visible."
                    : "All-vision is already ON for P" + (player + 1)
                        + " — fog of war is disabled.";
            }

            return changed
                ? "All-vision OFF for P" + (player + 1)
                    + " — normal fog of war restored."
                : "All-vision is already OFF for P" + (player + 1)
                    + " — normal fog of war is active.";
        }

        private string HandleSpeed(string[] args)
        {
            if (args.Length == 0)
            {
                return "Simulation speed: " + FormatFloat(Time.timeScale) + "x.";
            }

            if (args.Length > 1
                || !float.TryParse(
                    args[0],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out float speed)
                || float.IsNaN(speed)
                || float.IsInfinity(speed))
            {
                return "ERROR: usage: speed [0.25-8]";
            }

            float clamped = Math.Clamp(speed, 0.25f, 8f);
            Time.timeScale = clamped;
            return "Simulation speed set to " + FormatFloat(clamped) + "x."
                + (clamped != speed ? " (clamped to 0.25-8)" : string.Empty);
        }

        private string HandlePause()
        {
            if (!_controller.DevIsReady)
            {
                return RequireReady();
            }

            bool paused = _controller.DevTogglePause();
            return paused
                ? "Simulation paused. Use 'step [ticks]' to advance manually."
                : "Simulation resumed.";
        }

        private string HandleStep(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            int ticks = 1;
            if (args.Length > 0)
            {
                if (!int.TryParse(args[0], out ticks) || ticks < 1 || ticks > 2000)
                {
                    return "ERROR: usage: step [1-2000]";
                }

                if (args.Length > 1)
                {
                    return "ERROR: usage: step [1-2000]";
                }
            }

            int stepped = _controller.DevStepTicks(ticks);
            World world = _controller.World;
            return "Stepped " + stepped + " tick(s); now tick " + world.Tick
                + " (" + FormatFloat(world.Tick * SimulationTime.TickSeconds) + "s).";
        }

        private string HandleTeleport(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            int cellX;
            int cellY;
            if (args.Length == 1)
            {
                string target = args[0].ToLowerInvariant();
                if (target == "base")
                {
                    if (!_controller.DevTryGetPlayerAnchorCell(
                            _controller.ActiveOwnerPlayer,
                            out cellX,
                            out cellY))
                    {
                        return "ERROR: no base or spawn anchor for active player.";
                    }
                }
                else if (target == "selected")
                {
                    EntityView selected = _controller.SelectedView;
                    if (selected is UnitView unitView
                        && _controller.World.TryGetUnit(
                            unitView.UnitId,
                            out UnitState unit))
                    {
                        cellX = unit.CellX;
                        cellY = unit.CellY;
                    }
                    else if (selected is BuildingView buildingView
                        && _controller.World.TryGetBuilding(
                            buildingView.BuildingId,
                            out BuildingState building))
                    {
                        cellX = building.CellX;
                        cellY = building.CellY;
                    }
                    else if (_controller.HasSelectedCell)
                    {
                        cellX = _controller.SelectedCellX;
                        cellY = _controller.SelectedCellY;
                    }
                    else
                    {
                        return "ERROR: select a unit, building or terrain cell first.";
                    }
                }
                else
                {
                    return "ERROR: usage: tp <x> <y> | tp base | tp selected";
                }
            }
            else if (args.Length == 2
                && int.TryParse(args[0], out cellX)
                && int.TryParse(args[1], out cellY))
            {
                if (!_controller.Grid.InBounds(cellX, cellY))
                {
                    return "ERROR: cell (" + cellX + ", " + cellY
                        + ") is outside the map.";
                }
            }
            else
            {
                return "ERROR: usage: tp <x> <y> | tp base | tp selected";
            }

            if (!_controller.DevTryFocusCell(cellX, cellY))
            {
                return "ERROR: camera is unavailable or cannot focus that cell.";
            }

            return "Camera focused on cell (" + cellX + ", " + cellY + ").";
        }

        private string HandleZoom(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (args.Length != 1
                || !float.TryParse(
                    args[0],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out float size)
                || float.IsNaN(size)
                || float.IsInfinity(size))
            {
                return "ERROR: usage: zoom <15-1200>";
            }

            if (!_controller.DevSetCameraSize(size))
            {
                return "ERROR: orthographic camera is unavailable.";
            }

            return "Camera zoom (orthographic size): "
                + FormatFloat(_controller.DevGetCameraSize()) + ".";
        }

        private string HandleDamage(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (args.Length != 1
                || !float.TryParse(
                    args[0],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out float amount)
                || amount <= 0f
                || float.IsNaN(amount)
                || float.IsInfinity(amount))
            {
                return "ERROR: usage: damage <amount>";
            }

            if (_controller.SelectedCount == 0)
            {
                return "ERROR: nothing selected. Select units or buildings first.";
            }

            _controller.DevDamageSelected(
                amount,
                out int hits,
                out int destroyed,
                out _);
            string result = "Damaged " + hits + " selected entity(ies) for "
                + FormatFloat(amount) + "; destroyed " + destroyed + ".";
            if (_controller.World.IsMatchOver)
            {
                result += " Match ended: P" + (_controller.World.WinnerPlayer + 1)
                    + " wins.";
            }

            return result;
        }

        private string HandleKill(string[] args)
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            string mode = args.Length == 0 ? "selected" : args[0].ToLowerInvariant();
            if (args.Length > 1)
            {
                return "ERROR: usage: kill [selected|enemies|units]";
            }

            if (mode == "selected")
            {
                if (_controller.SelectedCount == 0)
                {
                    return "ERROR: nothing selected. Select units or buildings first.";
                }

                _controller.DevKillSelected(
                    out int units,
                    out int buildings,
                    out _);
                string message = "Destroyed " + units + " unit(s) and "
                    + buildings + " building(s).";
                if (_controller.World.IsMatchOver)
                {
                    message += " Match ended: P"
                        + (_controller.World.WinnerPlayer + 1) + " wins.";
                }

                return message;
            }

            if (mode == "enemies")
            {
                _controller.DevKillEnemies(
                    out int units,
                    out int buildings,
                    out _);
                string message = "Destroyed " + units + " enemy unit(s) and "
                    + buildings + " enemy building(s).";
                if (_controller.World.IsMatchOver)
                {
                    message += " Match ended: P"
                        + (_controller.World.WinnerPlayer + 1) + " wins.";
                }

                return message;
            }

            if (mode == "units")
            {
                int killed = _controller.DevKillAllUnits();
                return "Destroyed " + killed + " unit(s) on the whole map.";
            }

            return "ERROR: usage: kill [selected|enemies|units]";
        }

        private string HandleWin()
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (_controller.World.IsMatchOver)
            {
                return "ERROR: match is already over (winner P"
                    + (_controller.World.WinnerPlayer + 1) + ").";
            }

            int winner = _controller.ActiveOwnerPlayer;
            if (!_controller.DevEndMatch(winner))
            {
                return "ERROR: could not end match.";
            }

            return "Match ended: P" + (winner + 1) + " wins.";
        }

        private string HandleLose()
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            if (_controller.World.IsMatchOver)
            {
                return "ERROR: match is already over (winner P"
                    + (_controller.World.WinnerPlayer + 1) + ").";
            }

            int winner = _controller.DevGetOpponentPlayer(
                _controller.ActiveOwnerPlayer);
            if (!_controller.DevEndMatch(winner))
            {
                return "ERROR: could not end match.";
            }

            return "Match ended: P" + (winner + 1) + " wins (active player lost).";
        }

        private string ListUnits()
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            var builder = new StringBuilder("Units (spawn <unit> [count] [pN]):");
            UnitDefinitionCatalog catalog = _controller.DevUnitCatalog;
            for (int i = 0; i < catalog.Count; i++)
            {
                UnitDefinition definition = catalog.Get(i);
                builder.Append("\n  ")
                    .Append(definition.Id)
                    .Append("  — ")
                    .Append(DisplayUnitName(definition.Id));
            }

            return builder.ToString();
        }

        private string ListBuildings()
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            var builder = new StringBuilder("Buildings (building <name> [pN] [x y]):");
            BuildingDefinitionCatalog catalog = _controller.DevBuildingCatalog;
            for (int i = 0; i < catalog.Count; i++)
            {
                BuildingDefinition definition = catalog.Get(i);
                builder.Append("\n  ")
                    .Append(definition.Id)
                    .Append("  — ")
                    .Append(DisplayBuildingName(definition.Id));
            }

            return builder.ToString();
        }

        private string ListTechs()
        {
            string error = RequireReady();
            if (error != null)
            {
                return error;
            }

            TechCatalog catalog = _controller.TechCatalog;
            var builder = new StringBuilder("Technologies (research <name|#> [pN]):");
            for (int i = 0; i < catalog.Count; i++)
            {
                TechDefinition definition = catalog.Get(i);
                builder.Append("\n  [")
                    .Append(i)
                    .Append("] ")
                    .Append(definition.Id)
                    .Append("  — ")
                    .Append(definition.DisplayName);
            }

            return builder.ToString();
        }

        private string RequireReady()
        {
            return _controller.DevIsReady
                ? null
                : "ERROR: simulation is not initialized yet.";
        }

        private string ValidatePlayer(int player)
        {
            if (player < 0 || player >= _controller.DevPlayerCount)
            {
                return "ERROR: player P" + (player + 1)
                    + " does not exist (players: " + _controller.DevPlayerCount + ").";
            }

            return null;
        }

        private void SetResourceExact(int player, ResourceType type, int target)
        {
            World world = _controller.World;
            int current = world.GetResource(player, type);
            if (target > current)
            {
                world.AddResource(player, type, target - current);
            }
            else if (target < current)
            {
                world.TrySpendResource(player, type, current - target);
            }
        }

        private bool TryResolveUnitPrefix(
            string[] args,
            out string unitId,
            out int consumed)
        {
            int maxPrefix = Math.Min(4, args.Length);
            for (int length = maxPrefix; length >= 1; length--)
            {
                string phrase = JoinTokens(args, 0, length);
                unitId = ResolveUnitId(phrase);
                if (unitId != null)
                {
                    consumed = length;
                    return true;
                }
            }

            unitId = null;
            consumed = 0;
            return false;
        }

        private bool TryResolveBuildingPrefix(
            string[] args,
            out string buildingId,
            out int consumed)
        {
            int maxPrefix = Math.Min(4, args.Length);
            for (int length = maxPrefix; length >= 1; length--)
            {
                string phrase = JoinTokens(args, 0, length);
                buildingId = ResolveBuildingId(phrase);
                if (buildingId != null)
                {
                    consumed = length;
                    return true;
                }
            }

            buildingId = null;
            consumed = 0;
            return false;
        }

        private string ResolveUnitId(string phrase)
        {
            UnitDefinitionCatalog catalog = _controller.DevUnitCatalog;
            if (catalog == null)
            {
                return null;
            }

            string trimmed = phrase.Trim();
            if (catalog.TryGet(trimmed, out UnitDefinition exact))
            {
                return exact.Id;
            }

            string key = NormalizeKey(trimmed);
            string compact = key.Replace("_", string.Empty);
            if (UnitAliases.TryGetValue(key, out string aliasId)
                && catalog.IndexOf(aliasId) >= 0)
            {
                return aliasId;
            }

            if (UnitAliases.TryGetValue(compact, out string compactAliasId)
                && catalog.IndexOf(compactAliasId) >= 0)
            {
                return compactAliasId;
            }

            for (int i = 0; i < catalog.Count; i++)
            {
                UnitDefinition definition = catalog.Get(i);
                string full = NormalizeKey(definition.Id);
                string suffix = full.StartsWith("unit_dwarf_", StringComparison.Ordinal)
                    ? full.Substring("unit_dwarf_".Length)
                    : full;
                if (full == key
                    || full.Replace("_", string.Empty) == compact
                    || suffix == key
                    || suffix.Replace("_", string.Empty) == compact)
                {
                    return definition.Id;
                }
            }

            return null;
        }

        private string ResolveBuildingId(string phrase)
        {
            BuildingDefinitionCatalog catalog = _controller.DevBuildingCatalog;
            if (catalog == null)
            {
                return null;
            }

            string trimmed = phrase.Trim();
            int exact = catalog.IndexOf(trimmed);
            if (exact >= 0)
            {
                return catalog.Get(exact).Id;
            }

            string key = NormalizeKey(trimmed);
            string compact = key.Replace("_", string.Empty);
            if (BuildingAliases.TryGetValue(key, out string aliasId)
                && catalog.IndexOf(aliasId) >= 0)
            {
                return aliasId;
            }

            if (BuildingAliases.TryGetValue(compact, out string compactAliasId)
                && catalog.IndexOf(compactAliasId) >= 0)
            {
                return compactAliasId;
            }

            for (int i = 0; i < catalog.Count; i++)
            {
                BuildingDefinition definition = catalog.Get(i);
                string full = NormalizeKey(definition.Id);
                string suffix = full.StartsWith("building_dwarf_", StringComparison.Ordinal)
                    ? full.Substring("building_dwarf_".Length)
                    : full;
                if (full == key
                    || full.Replace("_", string.Empty) == compact
                    || suffix == key
                    || suffix.Replace("_", string.Empty) == compact)
                {
                    return definition.Id;
                }
            }

            return null;
        }

        private int ResolveTechIndex(string phrase)
        {
            TechCatalog catalog = _controller.TechCatalog;
            if (catalog == null)
            {
                return -1;
            }

            string trimmed = phrase.Trim();
            if (trimmed.StartsWith("#", StringComparison.Ordinal)
                && int.TryParse(
                    trimmed.Substring(1),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int hashIndex))
            {
                return (uint)hashIndex < (uint)catalog.Count ? hashIndex : -1;
            }

            int exact = catalog.IndexOf(trimmed);
            if (exact >= 0)
            {
                return exact;
            }

            string key = NormalizeKey(trimmed);
            string compact = key.Replace("_", string.Empty);
            for (int i = 0; i < catalog.Count; i++)
            {
                TechDefinition definition = catalog.Get(i);
                string full = NormalizeKey(definition.Id);
                string suffix = full.StartsWith("tech_dwarf_", StringComparison.Ordinal)
                    ? full.Substring("tech_dwarf_".Length)
                    : full;
                if (full == key
                    || full.Replace("_", string.Empty) == compact
                    || suffix == key
                    || suffix.Replace("_", string.Empty) == compact)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool TryParsePlayerToken(
            string token,
            bool allowBareNumber,
            out int player)
        {
            player = -1;
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }

            string lower = token.ToLowerInvariant();
            if (lower.Length >= 2
                && lower[0] == 'p'
                && int.TryParse(
                    lower.Substring(1),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int p))
            {
                if (p >= 1 && p <= 4)
                {
                    player = p - 1;
                    return true;
                }

                return false;
            }

            if (allowBareNumber
                && int.TryParse(
                    token,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int bare)
                && bare >= 1
                && bare <= 4)
            {
                player = bare - 1;
                return true;
            }

            return false;
        }

        private void AddHistory(string line)
        {
            if (_history.Count == 0 || _history[_history.Count - 1] != line)
            {
                if (_history.Count >= MaxCommandHistory)
                {
                    _history.RemoveAt(0);
                }

                _history.Add(line);
            }
        }

        private void SetInput(string text)
        {
            _input.Length = 0;
            if (!string.IsNullOrEmpty(text))
            {
                int length = Math.Min(text.Length, MaxInputLength);
                _input.Append(text, 0, length);
            }

            Touch();
        }

        private void Touch()
        {
            _version++;
        }

        private void AddMultiline(string text)
        {
            int start = 0;
            while (start <= text.Length)
            {
                int newline = text.IndexOf('\n', start);
                if (newline < 0)
                {
                    AddRawLine(text.Substring(start));
                    break;
                }

                AddRawLine(text.Substring(start, newline - start));
                start = newline + 1;
            }
        }

        private void AddRawLine(string line)
        {
            if (line == null)
            {
                line = string.Empty;
            }

            if (_lines.Count >= MaxOutputLines)
            {
                _lines.RemoveAt(0);
            }

            _lines.Add(line.Length > 420 ? line.Substring(0, 420) + "..." : line);
        }

        private static string[] Tokenize(string line)
        {
            var tokens = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (!inQuotes && char.IsWhiteSpace(c))
                {
                    if (current.Length > 0)
                    {
                        tokens.Add(current.ToString());
                        current.Length = 0;
                    }

                    continue;
                }

                current.Append(c);
            }

            if (current.Length > 0)
            {
                tokens.Add(current.ToString());
            }

            return tokens.ToArray();
        }

        private static string JoinTokens(string[] args, int start, int count)
        {
            if (count <= 0)
            {
                return string.Empty;
            }

            if (count == 1)
            {
                return args[start];
            }

            var builder = new StringBuilder();
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(args[start + i]);
            }

            return builder.ToString();
        }

        private static string NormalizeKey(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(value.Length);
            bool pendingSeparator = false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetterOrDigit(c))
                {
                    if (pendingSeparator && builder.Length > 0)
                    {
                        builder.Append('_');
                    }

                    builder.Append(char.ToLowerInvariant(c));
                    pendingSeparator = false;
                }
                else
                {
                    pendingSeparator = true;
                }
            }

            return builder.ToString();
        }

        private static void AddAliases(
            Dictionary<string, string> map,
            string id,
            params string[] aliases)
        {
            for (int i = 0; i < aliases.Length; i++)
            {
                string key = NormalizeKey(aliases[i]);
                map[key] = id;
                map[key.Replace("_", string.Empty)] = id;
            }
        }

        private static Dictionary<string, string> BuildUnitAliases()
        {
            var map = new Dictionary<string, string>();
            AddAliases(map, "unit.dwarf_miner", "miner", "worker");
            AddAliases(map, "unit.dwarf_infantry", "infantry", "warrior", "melee", "melee_infantry");
            AddAliases(map, "unit.dwarf_drilling_machine", "drilling", "drill", "drilling_machine");
            AddAliases(map, "unit.dwarf_steam_walker", "walker", "steam_walker");
            AddAliases(map, "unit.dwarf_steam_lance", "lance", "steam_lance");
            AddAliases(map, "unit.dwarf_steam_tank", "tank", "ironclad", "steam_ironclad", "steam_tank");
            AddAliases(map, "unit.dwarf_shieldbearer", "shield", "shieldbearer");
            AddAliases(map, "unit.dwarf_steam_borer", "borer", "steam_borer");
            AddAliases(map, "unit.dwarf_steam_repeater", "repeater", "steam_repeater", "rifleman");
            AddAliases(map, "unit.dwarf_rivet_cannon", "rivet", "cannon", "rivet_cannon");
            AddAliases(map, "unit.dwarf_tunnel_scout", "scout", "tunnel_scout");
            return map;
        }

        private static Dictionary<string, string> BuildBuildingAliases()
        {
            var map = new Dictionary<string, string>();
            AddAliases(map, "building.dwarf_main_base", "base", "main", "mainbase", "main_base", "hq");
            AddAliases(map, "building.dwarf_refinery", "refinery", "ref", "refine");
            AddAliases(map, "building.dwarf_barracks", "barracks", "rax");
            AddAliases(map, "building.dwarf_generator", "generator", "gen", "power");
            AddAliases(map, "building.dwarf_science_center", "science", "sciencecenter", "science_center", "lab");
            AddAliases(map, "building.dwarf_hangar", "hangar");
            AddAliases(map, "building.dwarf_barricade", "barricade", "wall", "barrier");
            AddAliases(map, "building.dwarf_listening_post", "listening", "listening_post", "listeningpost", "post");
            AddAliases(map, "building.dwarf_supply_depot", "supply", "supply_depot", "supplydepot", "depot");
            AddAliases(map, "building.dwarf_pump_station", "pump", "pump_station", "pumpstation");
            return map;
        }

        private static string DisplayUnitName(string unitId)
        {
            string name = unitId.StartsWith("unit.dwarf_", StringComparison.Ordinal)
                ? unitId.Substring("unit.dwarf_".Length)
                : unitId;
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(
                name.Replace('_', ' '));
        }

        private static string DisplayBuildingName(string buildingId)
        {
            string name = buildingId.StartsWith("building.dwarf_", StringComparison.Ordinal)
                ? buildingId.Substring("building.dwarf_".Length)
                : buildingId;
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(
                name.Replace('_', ' '));
        }

        private static string FormatFloat(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static void LogCommand(string line, string result)
        {
            string summary = string.IsNullOrEmpty(result)
                ? "ok"
                : result.Replace('\n', ' ');
            if (summary.Length > 160)
            {
                summary = summary.Substring(0, 160) + "...";
            }

            SimulationDebug.Log("DEV > " + line + " => " + summary);
        }
    }
}
