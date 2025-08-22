using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public class PackageCreator : EditorWindow
{
    private TextField _descriptionField;
    private TextField _displayNameField;
    private TextField _packageNameSuffixField;
    private TextField _rootNamespaceField;
    private TextField _versionField;
    private Button _createButton;
    private const string PackagePrefix = "com.";

    [MenuItem("Tools/Package Creator")]
    public static void ShowWindow()
    {
        var wnd = GetWindow<PackageCreator>();
        wnd.titleContent = new GUIContent("Package Creator");
        wnd.minSize = new Vector2(450, 300);
    }

    public void CreateGUI()
    {
        // Create the root visual container
        var root = rootVisualElement;

        // Add styles using inline styles
        var scrollView = new ScrollView
        {
            style =
            {
                paddingLeft = 10,
                paddingRight = 10,
                paddingTop = 10,
                paddingBottom = 10
            }
        };
        root.Add(scrollView);

        // Create a title
        var titleLabel = new Label("Create Embedded Package")
        {
            style =
            {
                fontSize = 16,
                unityFontStyleAndWeight = FontStyle.Bold,
                marginBottom = 10
            }
        };
        scrollView.Add(titleLabel);

        // Add help box
        var helpBox = new HelpBox("Enter the package name suffix (e.g. 'framework.ui'). The prefix 'com.' will be automatically added.", HelpBoxMessageType.Info)
        {
            style =
            {
                marginTop = 10,
                marginBottom = 10
            }
        };
        scrollView.Add(helpBox);

        // Package name field with prefix label
        var packageNameContainer = new VisualElement
        {
            style =
            {
                flexDirection = FlexDirection.Row,
                marginTop = 5,
                marginBottom = 5
            }
        };

        var packageNameLabel = new Label("Package Name")
        {
            style =
            {
                minWidth = 150,
                paddingTop = 3
            }
        };

        var prefixLabel = new Label(PackagePrefix + ".")
        {
            style =
            {
                width = 70,
                marginRight = 0,
                paddingTop = 3
            }
        };

        _packageNameSuffixField = new TextField
        {
            style =
            {
                flexGrow = 1
            }
        };
        // Register change callback to enable/disable create button
        _packageNameSuffixField.RegisterValueChangedCallback(OnPackageNameChanged);

        packageNameContainer.Add(packageNameLabel);
        packageNameContainer.Add(prefixLabel);
        packageNameContainer.Add(_packageNameSuffixField);

        scrollView.Add(packageNameContainer);

        // Display name field
        _displayNameField = new TextField("Display Name")
        {
            style =
            {
                marginTop = 10,
                marginBottom = 5
            }
        };
        scrollView.Add(_displayNameField);

        // Root namespace field
        _rootNamespaceField = new TextField("Root Namespace")
        {
            style =
            {
                marginTop = 10,
                marginBottom = 5
            }
        };
        scrollView.Add(_rootNamespaceField);

        // Version field
        _versionField = new TextField("Version")
        {
            value = "1.0.0",
            style =
            {
                marginTop = 10,
                marginBottom = 5
            }
        };
        scrollView.Add(_versionField);

        // Description field
        _descriptionField = new TextField("Description")
        {
            multiline = true,
            style =
            {
                height = 60,
                marginTop = 10,
                marginBottom = 10
            }
        };
        scrollView.Add(_descriptionField);

        // Create package button
        _createButton = new Button(OnCreatePackageClicked)
        {
            text = "Create Package",
            style =
            {
                height = 30,
                marginTop = 15
            }
        };
        // Disable button initially if no package name is entered
        _createButton.SetEnabled(!string.IsNullOrEmpty(_packageNameSuffixField.value));
        scrollView.Add(_createButton);
    }

    private void OnPackageNameChanged(ChangeEvent<string> evt)
    {
        // Enable/disable create button based on package name
        _createButton.SetEnabled(!string.IsNullOrEmpty(evt.newValue));

        // Auto-generate display name and namespace as the user types
        if (!string.IsNullOrEmpty(evt.newValue))
        {
            var packageName = $"{PackagePrefix}.{evt.newValue}";
            var parts = packageName.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3)
            {
                var displayName = string.Join(".", parts.Skip(1).Select(p => char.ToUpper(p[0]) + p[1..]));
                _displayNameField.value = displayName;
                _rootNamespaceField.value = displayName;
            }
        } 
        else 
        {
            _displayNameField.value = string.Empty;
            _rootNamespaceField.value = string.Empty;
        }
    }

    private void OnCreatePackageClicked()
    {
        if (string.IsNullOrEmpty(_packageNameSuffixField.value))
        {
            EditorUtility.DisplayDialog("Error", "Please enter a package name suffix", "OK");
            return;
        }

        // Combine prefix and suffix to form the full package name
        var packageName = $"{PackagePrefix}.{_packageNameSuffixField.value}";

        if (string.IsNullOrEmpty(_displayNameField.value))
        {
            // Generate display name from package name (e.g., com.framework.ui -> Framework.UI)
            var parts = packageName.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3)
            {
                _displayNameField.value = string.Join(".", parts.Skip(1).Select(p => char.ToUpper(p[0]) + p[1..]));
            }
            else
            {
                _displayNameField.value = packageName;
            }
        }

        if (string.IsNullOrEmpty(_rootNamespaceField.value))
        {
            // Use display name as root namespace by default
            _rootNamespaceField.value = _displayNameField.value;
        }

        CreatePackageStructure(packageName);
    }

    private void CreatePackageStructure(string packageName)
    {
        var packagesPath = "Packages";
        var packageRoot = Path.Combine(packagesPath, packageName);

        try
        {
            // Check if package directory already exists
            if (Directory.Exists(packageRoot))
            {
                var shouldReplace = EditorUtility.DisplayDialog(
                    "Package Already Exists",
                    $"A package with the name '{packageName}' already exists. Do you want to replace it?",
                    "Replace", "Cancel");

                if (!shouldReplace)
                    return;

                try
                {
                    Directory.Delete(packageRoot, true);
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to delete existing package directory: {e.Message}");
                    EditorUtility.DisplayDialog("Error", $"Failed to delete existing package directory: {e.Message}", "OK");
                    return;
                }
            }

            // Create main package directory
            Directory.CreateDirectory(packageRoot);

            // Create standard Unity package folders
            var directories = new[]
            {
                "Runtime",
                "Editor",
                "Tests"
            };

            foreach (var dir in directories) Directory.CreateDirectory(Path.Combine(packageRoot, dir));

            // Create package.json
            CreatePackageJson(packageRoot, packageName);

            // Create asmdef files
            CreateAsmdef(Path.Combine(packageRoot, "Runtime"), _rootNamespaceField.value, new string[] { }, false);
            CreateAsmdef(Path.Combine(packageRoot, "Editor"), $"{_rootNamespaceField.value}.Editor", new[] { _rootNamespaceField.value }, true);
            CreateAsmdef(Path.Combine(packageRoot, "Tests"), $"{_rootNamespaceField.value}.Tests", new[] { _rootNamespaceField.value }, false);

            AssetDatabase.Refresh();

            // Ask if user wants to open the package in explorer
            var openFolder = EditorUtility.DisplayDialog(
                "Success",
                $"Package '{packageName}' created successfully! Would you like to open the package folder?",
                "Open Folder", "Close");

            if (openFolder)
            {
                // Open the folder in explorer/finder
                EditorUtility.RevealInFinder(packageRoot);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error creating package: {e.Message}");
            EditorUtility.DisplayDialog("Error", $"Failed to create package: {e.Message}", "OK");
        }
    }

    private void CreatePackageJson(string packageRoot, string packageName)
    {
        var displayNameValue = string.IsNullOrEmpty(_displayNameField.value) ? packageName : _displayNameField.value;
        var descriptionValue = string.IsNullOrEmpty(_descriptionField.value) ? $"Package {packageName}" : _descriptionField.value;

        var json = $@"{{
  ""name"": ""{packageName}"",
  ""version"": ""{_versionField.value}"",
  ""displayName"": ""{displayNameValue}"",
  ""description"": ""{descriptionValue}"",
  ""unity"": ""6000.0.27"",
  ""author"": {{
    ""name"": ""Example Author"",
    ""url"": ""https://example.com""
  }}
}}";

        File.WriteAllText(Path.Combine(packageRoot, "package.json"), json);
    }

    private void CreateAsmdef(string directory, string asmdefName, string[] references, bool isEditorOnly)
    {
        string referencesJson;
        if (references.Length > 0)
        {
            referencesJson = string.Join(",\n    ", references.Select(r => $"\"{r}\""));
            referencesJson = $"  \"references\": [\n    {referencesJson}\n  ],\n";
        }
        else
        {
            referencesJson = "  \"references\": [\n  ],\n";
        }

        var platformsJson = isEditorOnly
            ? @"  ""includePlatforms"": [
    ""Editor""
  ],"
            : @"  ""includePlatforms"": [],";

        var rootNamespaceJson = $"  \"rootNamespace\": \"{_rootNamespaceField.value}\",\n";

        var json = $@"{{
  ""name"": ""{asmdefName}"",
{referencesJson}{rootNamespaceJson}{platformsJson}
  ""excludePlatforms"": [],
  ""allowUnsafeCode"": false,
  ""overrideReferences"": false,
  ""precompiledReferences"": [],
  ""autoReferenced"": true,
  ""defineConstraints"": [],
  ""versionDefines"": [],
  ""noEngineReferences"": false
}}";

        File.WriteAllText(Path.Combine(directory, $"{asmdefName}.asmdef"), json);
    }
}