
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
public static class WebGLInputPostprocess
{
    [PostProcessBuild(999)]
    public static void Patch(BuildTarget target,string output)
    {
        if(target!=BuildTarget.WebGL)return;
        string path=Path.Combine(output,"index.html");
        string html=File.ReadAllText(path);
        const string anchor="let canvas = document.querySelector(\"#unity-canvas\");";
        if(!html.Contains(anchor))throw new System.Exception("Unity WebGL canvas template changed.");
        if(html.Contains("VOLLEYBALL_INPUT_FIX"))return;
        string patch=@"
      // VOLLEYBALL_INPUT_FIX
      canvas.addEventListener(""contextmenu"", (event) => event.preventDefault());
      const nativePointerLock = canvas.requestPointerLock?.bind(canvas);
      if (nativePointerLock) canvas.requestPointerLock = (...args) => {
        const result = nativePointerLock(...args);
        if (result && typeof result.catch === ""function"") return result.catch(error => {
          if (error.name === ""WrongDocumentError"" || error.name === ""NotAllowedError"") {
            console.warn(""Click the game canvas to capture the mouse."");
            return;
          }
          throw error;
        });
        return result;
      };
";
        File.WriteAllText(path,html.Replace(anchor,anchor+patch));
    }
}
