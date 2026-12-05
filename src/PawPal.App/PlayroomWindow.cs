// SPDX-License-Identifier: Apache-2.0
using System;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using PawPal.Core;
using PawPal.Engine;
using PawPal.Infrastructure;

namespace PawPal;

internal sealed class PlayroomWindow : Window
{
    private readonly CompanionSession session;

    private readonly TextBlock status = new TextBlock
    {
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
    };

    private readonly Stopwatch timing = new Stopwatch();

    private PlayroomRound? round;

    private DispatcherTimer? gameTimer;

    private static readonly string[] Destinations = new string[3] { "Tunnel", "Hurdle", "Platform" };

    internal PlayroomWindow(CompanionSession session, bool desktopSettings = false)
    {
        this.session = session;
        base.Title = desktopSettings ? "Windows settings" : "PawPal Playroom";
        base.Width = 690.0;
        base.Height = 670.0;
        base.MinWidth = 430.0;
        base.MinHeight = 340.0;
        base.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        base.Style = (Style)FindResource(typeof(Window));
        DockPanel dockPanel = new DockPanel
        {
            Margin = new Thickness(18.0)
        };
        DockPanel.SetDock(status, Dock.Bottom);
        dockPanel.Children.Add(status);
        TabControl tabControl = new TabControl();
        dockPanel.Children.Add(tabControl);
        base.Content = dockPanel;
        if (desktopSettings)
        {
            BuildDesktop(Page(tabControl, "Startup and integrations"));
        }
        else
        {
            BuildGames(Page(tabControl, "Games"));
            BuildToys(Page(tabControl, "Toys and layouts"));
            BuildStudio(Page(tabControl, "Keepsakes"));
        }
        base.Closed += delegate
        {
            gameTimer?.Stop();
        };
    }

    private void BuildGames(Panel page)
    {
        Image scene = new Image
        {
            Width = 112.0,
            Height = 112.0,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        RenderOptions.SetBitmapScalingMode(scene, BitmapScalingMode.NearestNeighbor);
        page.Children.Add(scene);
        ComboBox gameChoice = Choice(page, "Game", Enum.GetValues<PlayroomGame>(), PlayroomGame.HideAndSeek);
        TextBlock prompt = Text(page, "Choose a game to begin.");
        WrapPanel wrapPanel = new WrapPanel();
        page.Children.Add(wrapPanel);
        Button[] moves = (from i in Enumerable.Range(0, 3)
            select new Button
            {
                Content = $"Spot {i + 1}",
                IsEnabled = false
            }).ToArray();
        Button click = new Button
        {
            Content = "Clicker",
            IsEnabled = false
        };
        for (int num = 0; num < moves.Length; num++)
        {
            int index = num;
            moves[num].Click += delegate
            {
                Move(index);
            };
            wrapPanel.Children.Add(moves[num]);
        }
        click.Click += delegate
        {
            PlayroomRound? playroomRound = round;
            if (playroomRound != null && playroomRound.Game == PlayroomGame.ClickerTraining && !playroomRound.Finished)
            {
                bool flag = playroomRound.TryClick(timing.Elapsed);
                timing.Restart();
                session.Respond(flag ? Activity.Trick : Activity.Nudge, flag ? "Good timing!" : "Wait for the cue.");
                Refresh();
            }
        };
        wrapPanel.Children.Add(click);
        Button(page, "Start game", delegate
        {
            if (HasPet() && gameChoice.SelectedItem is PlayroomGame playroomGame)
            {
                if (playroomGame == PlayroomGame.Teamwork && session.Settings.OtherPet is null)
                {
                    status.Text = "Adopt both companions to play together.";
                }
                else
                {
                    round = new PlayroomRound(playroomGame, Random.Shared);
                    timing.Restart();
                    scene.Source = Sprites.Get(session.Settings.Species, Activity.Idle, 0, session.Settings.Coat, session.Settings.PetStyle);
                    gameTimer?.Stop();
                    if (playroomGame == PlayroomGame.ClickerTraining)
                    {
                        gameTimer = new DispatcherTimer
                        {
                            Interval = TimeSpan.FromMilliseconds(100L)
                        };
                        gameTimer.Tick += delegate
                        {
                            PlayroomRound? playroomRound = round;
                            if (playroomRound != null && !playroomRound.Finished)
                            {
                                long elapsedMilliseconds = timing.ElapsedMilliseconds;
                                bool flag = elapsedMilliseconds >= 850 && elapsedMilliseconds <= 1850;
                                scene.Source = Sprites.Get(session.Settings.Species, flag ? Activity.Trick : Activity.Idle, 0, session.Settings.Coat, session.Settings.PetStyle);
                                prompt.Text = $"{(flag ? "Click now" : "Wait for the pose")} · {round.Step}/3";
                                if (timing.ElapsedMilliseconds > 2400)
                                {
                                    timing.Restart();
                                }
                            }
                        };
                        gameTimer.Start();
                    }
                    Refresh();
                }
            }
        });
        Button(page, "Perform learned trick", delegate
        {
            if (HasPet() && session.Settings.Life.Playroom.Lessons >= 3)
            {
                session.Respond(Activity.Trick, (session.Settings.Species == Species.Cat) ? "High five!" : "Spin!");
            }
            else
            {
                status.Text = "Finish three trick lessons to unlock a trick.";
            }
        });
        Button(page, "Groom companion", delegate
        {
            if (HasPet())
            {
                PlayroomProgress playroom = session.Settings.Life.Playroom;
                session.SaveProgress(playroom with
                {
                    Grooming = Math.Min(9999, playroom.Grooming + 1)
                }, "Grooming saved.");
                session.Respond(Activity.Groom, (playroom.Grooming < 2) ? "A gentle brush." : "Your pet settles into the brushing.");
            }
        });
        Button(page, "Tuck under blanket", session.PutOnBlanket);
        Slider toyPosition = new Slider
        {
            Minimum = 0.0,
            Maximum = 100.0,
            Value = 50.0,
            TickFrequency = 5.0,
            IsSnapToTickEnabled = true
        };
        Label(page, "Keyboard toy position", toyPosition);
        page.Children.Add(toyPosition);
        Button(page, "Toss at selected position", delegate
        {
            session.KeyboardToy((int)toyPosition.Value);
        });
        Button(page, "Call your pet", session.RecallPet);
        TextBlock breakStatus = Text(page, "");
        Button(page, "Start a two-minute break", delegate
        {
            gameTimer?.Stop();
            round = null;
            timing.Restart();
            session.Respond(Activity.Yawn, "Time to stretch.");
            gameTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1L)
            };
            int previous = -1;
            gameTimer.Tick += delegate
            {
                int num2 = Math.Max(0, 120 - (int)timing.Elapsed.TotalSeconds);
                int num3 = num2 / 4;
                breakStatus.Text = ((num2 == 0) ? "Break complete." : $"{((num3 % 2 == 0) ? "Breathe in" : "Breathe out")} · {num2}s");
                if (previous != num3)
                {
                    previous = num3;
                    scene.Source = Sprites.Get(session.Settings.Species, (num3 % 2 == 0) ? Activity.Greet : Activity.Yawn, 0, session.Settings.Coat, session.Settings.PetStyle);
                }
                if (num2 == 0)
                {
                    gameTimer.Stop();
                }
            };
            gameTimer.Start();
        });
        void Move(int move)
        {
            if (round != null && !round.Finished && round.Game != PlayroomGame.ClickerTraining)
            {
                bool flag = round.TryMove(move);
                Activity activity = (flag ? Activity.Trick : Activity.Nudge);
                scene.Source = Sprites.Get(session.Settings.Species, activity, 0, session.Settings.Coat, session.Settings.PetStyle);
                session.Respond(activity, flag ? "Good move." : "Try that cue again.");
                Refresh();
            }
        }
        void Refresh()
        {
            if (round != null)
            {
                bool flag = round.Game == PlayroomGame.ClickerTraining;
                click.IsEnabled = flag && !round.Finished;
                for (int i = 0; i < moves.Length; i++)
                {
                    moves[i].IsEnabled = !flag && !round.Finished;
                    moves[i].Content = ((round.Game == PlayroomGame.ObstacleCourse) ? Destinations[i] : ((round.Game == PlayroomGame.TrickTraining) ? (new string[3] { "Call", "Cue", "Reward" })[i] : ((round.Game == PlayroomGame.Teamwork) ? (new string[3] { "Pass", "Pounce", "Bring it back" })[i] : $"{((round.Game == PlayroomGame.TreatPuzzle) ? "Cup" : "Box")} {i + 1}")));
                }
                if (!round.Finished)
                {
                    TextBlock textBlock = prompt;
                    textBlock.Text = round.Game switch
                    {
                        PlayroomGame.HideAndSeek => $"A tail moves near box {round.Hidden + 1}.",
                        PlayroomGame.TreatPuzzle => "Choose the cup hiding the treat.",
                        PlayroomGame.ClickerTraining => $"Click when the pet strikes a pose. {round.Step}/3",
                        _ => $"Next cue · {moves[round.Step].Content}",
                    };
                }
                else
                {
                    gameTimer?.Stop();
                    if (round.Won)
                    {
                        PlayroomProgress playroomProgress = PlayroomActivities.Reward(session.Settings.Life.Playroom, round.Game);
                        session.SaveProgress(playroomProgress, "Round complete.");
                        prompt.Text = ((round.Game == PlayroomGame.TrickTraining && playroomProgress.Lessons >= 3) ? "Trick unlocked." : "Well done.");
                    }
                    else
                    {
                        prompt.Text = $"Try again. The answer was {((round.Game == PlayroomGame.TreatPuzzle) ? "cup" : "box")} {round.Hidden + 1}.";
                    }
                }
            }
        }
    }

    private void BuildToys(Panel page)
    {
        PlayroomProgress playroom = session.Settings.Life.Playroom;
        ComboBox style = Choice(page, "Play preference", Enum.GetValues<PlayStyle>(), playroom.Style);
        ComboBox shape = Choice(page, "Toy shape", Enum.GetValues<ToyShape>(), playroom.Toy.Shape);
        ComboBox motion = Choice(page, "Toy movement", Enum.GetValues<ToyMotion>(), playroom.Toy.Motion);
        ComboBox color = Choice(page, "Toy color", Enum.GetValues<RoomColor>(), playroom.Toy.Color);
        Button(page, "Save toy", delegate
        {
            if (HasPet())
            {
                session.SaveProgress(session.Settings.Life.Playroom with
                {
                    Style = (PlayStyle)style.SelectedItem,
                    Toy = new ToyDesign((ToyShape)shape.SelectedItem, (ToyMotion)motion.SelectedItem, (RoomColor)color.SelectedItem)
                }, "Toy saved.");
                status.Text = "Toy saved.";
            }
        });
        Button(page, "Toss toy", delegate
        {
            session.StartToy();
        });
        AutomationProperties.SetAutomationId(Button(page, "Arrange interactive habitat…", delegate
        {
            session.OpenRoomEditor(this);
        }), "ArrangeInteractiveHabitat");
        Text(page, "Add a Door to a room and save two distinct habitats. When the pet approaches the door it can visit the other room.");
        TextBox name = Entry(page, "Blueprint name", "Home", 24);
        Button(page, "Export room blueprint", delegate
        {
            RoomBlueprint? blueprint = session.MakeBlueprint(name.Text.Trim());
            if (blueprint is null || !blueprint.IsValid())
            {
                status.Text = "Enter a room name and choose a habitat.";
            }
            else
            {
                SaveFileDialog file = new SaveFileDialog
                {
                    Filter = "PawPal room (*.json)|*.json",
                    FileName = "pawpal-room.json"
                };
                if (file.ShowDialog(this) == true)
                {
                    FileAction(delegate
                    {
                        RoomBlueprints.Save(file.FileName, blueprint);
                    }, "Blueprint saved.");
                }
            }
        });
        Button(page, "Import room blueprint", delegate
        {
            OpenFileDialog file = new OpenFileDialog
            {
                Filter = "PawPal room (*.json)|*.json"
            };
            if (file.ShowDialog(this) == true)
            {
                FileAction(delegate
                {
                    session.UseBlueprint(RoomBlueprints.Load(file.FileName));
                }, "Blueprint loaded.");
            }
        });
    }

    private void BuildStudio(Panel page)
    {
        TextBlock treasures = Text(page, TreasureList());
        Button(page, "Check lost-and-found", delegate
        {
            treasures.Text = TreasureList();
        });
        DatePicker date = new DatePicker
        {
            SelectedDate = DateTime.Today.AddDays(1.0)
        };
        page.Children.Add(date);
        TextBox letter = Entry(page, "Letter to your future self", "", 160);
        Button(page, "Seal your letter", delegate
        {
            if (HasPet())
            {
                DateTime? selectedDate = date.SelectedDate;
                if (selectedDate.HasValue)
                {
                    DateTime valueOrDefault = selectedDate.GetValueOrDefault();
                    if (!(valueOrDefault.Date < DateTime.Today) && TextRules.IsValid(letter.Text.Trim(), 160) && letter.Text.Trim().Length != 0)
                    {
                        session.SaveProgress(session.Settings.Life.Playroom with
                        {
                            Letter = new DatedLetter(DateOnly.FromDateTime(valueOrDefault), letter.Text.Trim())
                        }, "Letter sealed.");
                        letter.Clear();
                        status.Text = "Letter sealed.";
                        return;
                    }
                }
            }
            status.Text = "Choose a date and enter a short letter.";
        });
        Button(page, "Open letter", delegate
        {
            DatedLetter? letter2 = session.Settings.Life.Playroom.Letter;
            status.Text = ((letter2 is null) ? "No sealed letter." : ((letter2.OpensOn > DateOnly.FromDateTime(DateTime.Today)) ? $"Your letter opens on {letter2.OpensOn:d}." : letter2.Text));
        });
        ComboBox pose = Choice(page, "Pose", new Activity[3]
        {
            Activity.Greet,
            Activity.Sleep,
            Activity.Trick
        }, Activity.Greet);
        ComboBox backdrop = Choice(page, "Backdrop", new RoomColor[3]
        {
            RoomColor.Lavender,
            RoomColor.Mint,
            RoomColor.Amber
        }, RoomColor.Lavender);
        Button(page, "Save photo booth PNG", delegate
        {
            SaveArt(gif: false, (Activity)pose.SelectedItem, (RoomColor)backdrop.SelectedItem);
        });
        Button(page, "Export animated sticker GIF", delegate
        {
            SaveArt(gif: true, (Activity)pose.SelectedItem, (RoomColor)backdrop.SelectedItem);
        });
        Button(page, "Save weekly recap PNG", delegate
        {
            SaveArt(gif: false, Activity.Greet, RoomColor.Lavender, recap: true);
        });
        Button(page, "Save monthly recap PNG", delegate
        {
            SaveArt(gif: false, Activity.Greet, RoomColor.Mint, recap: true, 30);
        });
        string TreasureList()
        {
            if (session.Settings.Life.Playroom.Treasures.Length != 0)
            {
                return string.Join(" · ", session.Settings.Life.Playroom.Treasures);
            }
            return "Your lost-and-found box is empty.";
        }
    }

    private void SaveArt(bool gif, Activity pose, RoomColor backdrop, bool recap = false, int days = 7)
    {
        if (!HasPet())
        {
            return;
        }
        SaveFileDialog file = new SaveFileDialog
        {
            Filter = (gif ? "Animated GIF (*.gif)|*.gif" : "PNG image (*.png)|*.png"),
            FileName = (gif ? "pawpal-sticker.gif" : (recap ? "pawpal-recap.png" : "pawpal-photo.png"))
        };
        if (file.ShowDialog(this) != true)
        {
            return;
        }
        FileAction(delegate
        {
            BitmapEncoder bitmapEncoder = (gif ? ((BitmapEncoder)new GifBitmapEncoder()) : ((BitmapEncoder)new PngBitmapEncoder()));
            Preferences settings = session.Settings;
            int num = (gif ? 144 : 480);
            int num2 = (gif ? 144 : 320);
            for (int i = 0; i < ((!gif) ? 1 : 3); i++)
            {
                DrawingVisual drawingVisual = new DrawingVisual();
                RenderOptions.SetBitmapScalingMode(drawingVisual, BitmapScalingMode.NearestNeighbor);
                using (DrawingContext drawingContext = drawingVisual.RenderOpen())
                {
                    if (!gif)
                    {
                        drawingContext.DrawRectangle(new SolidColorBrush(Overlay.ColorFor(backdrop)), null, new Rect(0.0, 0.0, num, num2));
                    }
                    drawingContext.DrawImage(Sprites.Get(settings.Species, pose, i, settings.Coat, settings.PetStyle), gif ? new Rect(0.0, 0.0, 144.0, 144.0) : new Rect(32.0, 38.0, 144.0, 144.0));
                    if (!gif)
                    {
                        PetProfile? otherPet = settings.OtherPet;
                        if (otherPet is not null)
                        {
                            drawingContext.DrawImage(Sprites.Get(otherPet.Species, pose, i, otherPet.Coat, settings.PetStyle), new Rect(235.0, 38.0, 144.0, 144.0));
                        }
                    }
                    if (recap)
                    {
                        int value = settings.Care.Journal.Count((BondEntry entry) => entry.When >= DateTimeOffset.UtcNow.AddDays(-days));
                        int value2 = settings.Life.Memories.Count((Memory entry) => entry.When >= DateTimeOffset.UtcNow.AddDays(-days));
                        string textToFormat = $"{settings.Name} · last {days} days\n{value} recent care actions · {value2} scrapbook memories\nLifetime progress · {settings.Life.Playroom.Lessons} trick lessons";
                        drawingContext.DrawText(new FormattedText(textToFormat, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 18.0, Brushes.Black, 1.0), new Point(30.0, 200.0));
                    }
                }
                RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(num, num2, 96.0, 96.0, PixelFormats.Pbgra32);
                renderTargetBitmap.Render(drawingVisual);
                BitmapMetadata? bitmapMetadata = null;
                if (gif)
                {
                    bitmapMetadata = new BitmapMetadata("gif");
                    bitmapMetadata.SetQuery("/grctlext/Delay", (ushort)19);
                    bitmapMetadata.SetQuery("/grctlext/Disposal", (byte)2);
                }
                bitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap, null, bitmapMetadata, null));
            }
            using FileStream stream = File.Create(file.FileName);
            bitmapEncoder.Save(stream);
        }, "Export saved.");
    }

    private void BuildDesktop(Panel page)
    {
        DesktopAutomation automation = session.Settings.Automation;
        Check(page, "Pause for fullscreen windows", automation.FullscreenPause, delegate(bool v)
        {
            SaveAutomation((DesktopAutomation a) => a with
            {
                FullscreenPause = v
            });
        });
        Check(page, "Reduce updates on battery", automation.BatterySaver, delegate(bool v)
        {
            SaveAutomation((DesktopAutomation a) => a with
            {
                BatterySaver = v
            });
        });
        Check(page, "Enable global shortcuts", automation.GlobalShortcuts, delegate(bool v)
        {
            SaveAutomation((DesktopAutomation a) => a with
            {
                GlobalShortcuts = v
            });
        });
        Text(page, "Ctrl+Alt+P shows or hides the pet. Ctrl+Alt+O opens PawPal. Ctrl+Alt+I toggles click-through.");
        bool? startsWithWindows = session.StartsWithWindows;
        CheckBox startup = new CheckBox
        {
            Content = "Start with Windows",
            IsChecked = startsWithWindows,
            IsEnabled = startsWithWindows.HasValue
        };
        CheckBox tray = new CheckBox
        {
            Content = "Start quietly in the tray",
            IsChecked = true,
            IsEnabled = startsWithWindows.HasValue
        };
        page.Children.Add(startup);
        page.Children.Add(tray);
        if (!startsWithWindows.HasValue)
            Text(page, "Windows startup settings are unavailable in this session.");
        Button(page, "Apply startup preference", delegate
        {
            FileAction(delegate
            {
                session.SetStartup(startup.IsChecked == true, tray.IsChecked == true);
            }, "Startup preference applied.");
        }).IsEnabled = startsWithWindows.HasValue;
        TextBox name = Entry(page, "Executable name", "", 64);
        ComboBox mode = Choice(page, "When this app is active", Enum.GetValues<AppPetMode>(), AppPetMode.Hide);
        TextBox habitat = Entry(page, "Saved habitat name for switch rules", "", 24);
        StackPanel rules = new StackPanel();
        Button(page, "Save app rule", delegate
        {
            string process = name.Text.Trim();
            if (process.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                string text = process;
                process = text.Substring(0, text.Length - 4);
            }
            AppPetRule rule = new AppPetRule(process, (AppPetMode)mode.SelectedItem, habitat.Text.Trim());
            AppPetRule[] remaining = session.Settings.Automation.Rules.Where((AppPetRule r) => !r.Process.Equals(process, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (!rule.IsValid() || remaining.Length == 8 || (rule.Mode == AppPetMode.Habitat && !session.Settings.Habitats.Any((SavedHabitat item) => item.Name.Equals(rule.Habitat, StringComparison.OrdinalIgnoreCase))))
            {
                status.Text = "Enter a valid executable and, for switch rules, a saved habitat.";
            }
            else
            {
                SaveAutomation(a => a with { Rules = [.. remaining, rule] });
                RefreshRules();
            }
        });
        page.Children.Add(rules);
        RefreshRules();
        void RefreshRules()
        {
            rules.Children.Clear();
            AppPetRule[] rules2 = session.Settings.Automation.Rules;
            foreach (AppPetRule rule in rules2)
            {
                Button(rules, $"Remove {rule.Process} · {rule.Mode}", delegate
                {
                    SaveAutomation((DesktopAutomation a) => a with
                    {
                        Rules = a.Rules.Where((AppPetRule r) => r != rule).ToArray()
                    });
                    RefreshRules();
                });
            }
        }
    }

    private void SaveAutomation(Func<DesktopAutomation, DesktopAutomation> change)
    {
        session.Apply(session.Settings with
        {
            Automation = change(session.Settings.Automation)
        }, "Windows preference saved.");
    }

    private bool HasPet()
    {
        if (session.Settings.Name.Length != 0)
        {
            return true;
        }
        status.Text = "Adopt a companion first.";
        return false;
    }

    private void FileAction(Action action, string success)
    {
        try
        {
            action();
            status.Text = success;
        }
        catch (Exception ex) when (((ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is JsonException || ex is InvalidOperationException || ex is SecurityException || ex is NotSupportedException) ? 1 : 0) != 0)
        {
            status.Text = "PawPal could not complete this file or settings operation.";
        }
    }

    private static StackPanel Page(TabControl tabs, string name)
    {
        StackPanel stackPanel = new StackPanel
        {
            Margin = new Thickness(12.0)
        };
        tabs.Items.Add(new TabItem
        {
            Header = name,
            Content = new ScrollViewer
            {
                Content = stackPanel
            }
        });
        return stackPanel;
    }

    private static TextBlock Text(Panel pane, string value)
    {
        TextBlock textBlock = new TextBlock
        {
            Text = value,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0.0, 4.0, 0.0, 8.0)
        };
        pane.Children.Add(textBlock);
        return textBlock;
    }

    private static void Label(Panel pane, string title, Control control)
    {
        pane.Children.Add(new Label
        {
            Content = title,
            Target = control
        });
    }

    private static TextBox Entry(Panel pane, string title, string value, int max)
    {
        TextBox textBox = new TextBox
        {
            Text = value,
            MaxLength = max
        };
        Label(pane, title, textBox);
        pane.Children.Add(textBox);
        return textBox;
    }

    private static ComboBox Choice<T>(Panel pane, string title, T[] choices, T selected)
    {
        ComboBox comboBox = new ComboBox
        {
            ItemsSource = choices,
            SelectedItem = selected
        };
        Label(pane, title, comboBox);
        pane.Children.Add(comboBox);
        return comboBox;
    }

    private static void Check(Panel pane, string title, bool value, Action<bool> apply)
    {
        CheckBox checkBox = new CheckBox
        {
            Content = title,
            IsChecked = value,
            Margin = new Thickness(0.0, 3.0, 0.0, 6.0)
        };
        checkBox.Checked += delegate
        {
            apply(obj: true);
        };
        checkBox.Unchecked += delegate
        {
            apply(obj: false);
        };
        pane.Children.Add(checkBox);
    }

    private static Button Button(Panel pane, string title, Action run)
    {
        Button button = new Button
        {
            Content = title,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0.0, 3.0, 7.0, 5.0)
        };
        button.Click += delegate
        {
            run();
        };
        pane.Children.Add(button);
        return button;
    }
}
