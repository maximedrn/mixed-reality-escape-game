namespace Project.Editor
{
    using System;
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using UnityEditor;
    using UnityEngine;
    using static Project.Spatial.Infrastructure.QuestRoomCaptureProtocol;

    /// <summary>Lists headset rooms and downloads the selected scan.</summary>
    internal sealed class QuestRoomExportWindow : EditorWindow
    {
        private const int CatalogWaitSeconds = 20;
        private const int CatalogPollSeconds = 1;
        private const int IdDisplayLength = 8;

        private QuestRoomCaptureConnection _connection;
        private Room[] _rooms = Array.Empty<Room>();
        private string _selection;
        private string _exported;
        private string _failure;
        private bool _busy;

        [MenuItem(WorkspaceMenuPaths.ExportMruk)]
        private static void Open()
        {
            QuestRoomExportWindow window = ShowWindow();
            if (window._connection == null && !window._busy)
            {
                _ = window.Launch(false);
            }
        }

        [MenuItem(WorkspaceMenuPaths.ScanMruk)]
        private static void Scan()
        {
            QuestRoomExportWindow window = ShowWindow();
            if (!window._busy)
            {
                _ = window.Launch(true);
            }
        }

        private static QuestRoomExportWindow ShowWindow() =>
            GetWindow<QuestRoomExportWindow>(
                Label(TextId.Workspace_RoomCapture_Title)
            );

        private async Task Launch(bool scan)
        {
            await Run(async () =>
            {
                this._rooms = Array.Empty<Room>();
                this._connection = await QuestRoomCaptureConnection.Launch(
                    scan
                );
                if (this._connection != null)
                {
                    await this.Refresh(wait: true);
                }
            });
        }

        private async Task Refresh(bool wait)
        {
            DateTime limit = DateTime.UtcNow.AddSeconds(CatalogWaitSeconds);
            do
            {
                try
                {
                    Room[] rooms = await this._connection.ReadRooms();
                    if (rooms?.Length > 0)
                    {
                        this._rooms = rooms
                            .Where(room =>
                                room != null
                                && Guid.TryParseExact(room.Id, IdFormat, out _)
                            )
                            .ToArray();
                        return;
                    }
                }
                catch (InvalidOperationException) when (wait)
                {
                    // The capture activity has yet to publish its first index.
                }

                if (wait)
                {
                    await Task.Delay(TimeSpan.FromSeconds(CatalogPollSeconds));
                }
            } while (wait && DateTime.UtcNow < limit && this);
        }

        private async Task Run(Func<Task> work)
        {
            this._busy = true;
            this._failure = null;
            try
            {
                await work();
            }
            catch (Exception exception)
            {
                this._failure = exception.Message;
            }
            finally
            {
                this._busy = false;
                if (this)
                {
                    this.Repaint();
                }
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                Label(TextId.Workspace_RoomCapture_Instruction),
                MessageType.Info
            );
            using (new EditorGUI.DisabledScope(this._busy))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (
                        GUILayout.Button(
                            Label(TextId.Workspace_RoomCapture_Open)
                        )
                    )
                    {
                        _ = this.Launch(false);
                    }

                    if (
                        this._connection != null
                        && GUILayout.Button(
                            Label(TextId.Workspace_RoomCapture_Refresh)
                        )
                    )
                    {
                        _ = this.Run(() => this.Refresh(wait: false));
                    }
                }

                this.DrawSelection();
            }

            if (this._busy || this._rooms.Length == 0)
            {
                EditorGUILayout.LabelField(
                    Label(TextId.Workspace_RoomCapture_Waiting)
                );
            }

            if (!string.IsNullOrEmpty(this._failure))
            {
                EditorGUILayout.HelpBox(this._failure, MessageType.Error);
            }

            if (!string.IsNullOrEmpty(this._exported))
            {
                EditorGUILayout.SelectableLabel(this._exported);
                if (
                    GUILayout.Button(Label(TextId.Workspace_RoomCapture_Create))
                )
                {
                    ScanSpaceImportWindow.OpenForCapture(this._exported);
                }
            }
        }

        private void DrawSelection()
        {
            if (this._rooms.Length == 0)
            {
                return;
            }

            int current = Math.Max(
                0,
                Array.FindIndex(this._rooms, room => room.Id == this._selection)
            );
            int selected = EditorGUILayout.Popup(
                Label(TextId.Workspace_RoomCapture_Room),
                current,
                this._rooms.Select(RoomLabel).ToArray()
            );
            Room room = this._rooms[selected];
            this._selection = room.Id;
            bool ready = !string.IsNullOrEmpty(room.Capture);
            if (!ready)
            {
                EditorGUILayout.HelpBox(
                    Label(TextId.Workspace_RoomCapture_NotReady),
                    MessageType.Info
                );
            }

            using (new EditorGUI.DisabledScope(!ready))
            {
                if (
                    GUILayout.Button(
                        Label(TextId.Workspace_RoomCapture_Download)
                    )
                )
                {
                    _ = this.Run(async () =>
                        this._exported = await this._connection.Export(room)
                    );
                }
            }
        }

        private static string RoomLabel(Room room)
        {
            string shortId = room.Id[..IdDisplayLength];
            string status = room.Active
                ? Label(TextId.Workspace_RoomCapture_Active)
                : string.Empty;
            string date =
                room.CreatedUtc > 0
                    ? new DateTime(room.CreatedUtc, DateTimeKind.Utc)
                        .ToLocalTime()
                        .ToString("g", CultureInfo.CurrentCulture)
                    : Label(TextId.Workspace_RoomCapture_NoFile);
            return $"{shortId}  {date}  {status}";
        }

        private static string Label(TextId key) => GameConfiguration.Text(key);
    }
}
