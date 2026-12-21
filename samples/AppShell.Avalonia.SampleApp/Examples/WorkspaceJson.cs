namespace AppShell.Avalonia.SampleApp.Examples;

using System.Text.Json;
using System.Text.Json.Serialization;
using global::AppShell.Avalonia.Navigation.State;
using global::AppShell.Avalonia.SampleApp.ViewModels.Mail;

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(MailMessage))]
[JsonSerializable(typeof(NavigationState<JsonElement>), TypeInfoPropertyName = "Snapshot")]
internal partial class WorkspaceJson : JsonSerializerContext;
