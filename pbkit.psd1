# Which scripts tools\check.ps1 and tools\preview.ps1 work on. Copy this file next to your
# own script, change the paths, and pass it with -Config.
@{
    # key -> script file, relative to this file. Keys are short lower-case names: the preview
    # PNGs are called <key>_<screen>.png and the scenario's namespace must be PB_<key>.
    Scripts = @{
        kit     = 'kit\DutcScreenKit.cs'    # compiled on its own: proves the paste-in file needs nothing else
        starter = 'starter\Script.cs'
    }
    # preview scenario files (a * wildcard is fine), relative to this file
    Scenarios = 'starter\preview.cs'
}
