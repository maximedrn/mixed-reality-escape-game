namespace Project.Editor
{
    using System.IO;
    using Project.Core.Configuration;
    using UnityEditor.AssetImporters;
    using UnityEngine;

    /// <summary>
    /// Imports commentable JSON as a text asset without rewriting the source.
    /// </summary>
    [ScriptedImporter(
        ConfigurationProtocol.JsoncImporterVersion,
        ConfigurationProtocol.JsoncExtension
    )]
    public sealed class JsoncImporter : ScriptedImporter
    {
        /// <summary>
        /// Creates the text resource consumed by configuration loading.
        /// </summary>
        /// <param name="ctx">The Unity import context.</param>
        public override void OnImportAsset(AssetImportContext ctx)
        {
            TextAsset asset = new TextAsset(File.ReadAllText(ctx.assetPath));
            ctx.AddObjectToAsset(
                ConfigurationProtocol.JsoncAssetIdentifier,
                asset
            );
            ctx.SetMainObject(asset);
        }
    }
}
