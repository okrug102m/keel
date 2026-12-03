#!/usr/bin/env sh
# Read-only audit of a consumer project against Keel 5.3.0.
# Usage: keel-audit.sh [project-dir]
# Prints findings; never modifies anything.

set -u

root=${1:-.}

say() { printf '\n== %s ==\n' "$1"; }
scan() {
  pattern=$1
  label=$2
  # Generated resource/string tables are data, not hand-written MVVM code.
  hits=$(grep -rnE "$pattern" "$root" \
    --include='*.cs' --include='*.axaml' --include='*.csproj' \
    --exclude-dir=obj --exclude-dir=bin --exclude-dir=.git 2>/dev/null \
    | grep -vE '/([^/]*(Strings|Resources)[^/]*)\.cs:[0-9]+:')
  if [ -n "$hits" ]; then
    printf '%s\n' "$hits"
    printf '  ^ %s\n' "$label"
  fi
}

say "Environment"
if command -v dotnet >/dev/null 2>&1; then
  printf 'dotnet: %s\n' "$(dotnet --version 2>/dev/null)"
  case "$(dotnet --version 2>/dev/null)" in
    10.*) printf 'ok: .NET 10\n' ;;
    *) printf 'PROBLEM: Keel 5.3.0 needs .NET 10\n' ;;
  esac
else
  printf 'PROBLEM: dotnet not found\n'
fi

say "Projects and Keel version"
find "$root" -name '*.csproj' -not -path '*/obj/*' -not -path '*/bin/*' 2>/dev/null | while read -r csproj; do
  tfm=$(grep -oE '<TargetFrameworks?>[^<]+' "$csproj" | head -1 | sed 's/.*>//')
  ver=$(grep -oE 'Include="Keel[^"]*"[^>]*Version="[^"]+"' "$csproj" | head -3)
  printf '%s | %s\n' "$csproj" "${tfm:-no TFM}"
  [ -n "$ver" ] && printf '  %s\n' "$ver"
done

say "Removed in 5.3.0 (will not compile)"
scan '\bViewLocator\b' 'use [View] + UseKeelDataTemplates / IViewTable'
scan 'UseDataTemplatesBuilderByAttributes' 'use UseKeelDataTemplates()'
scan '\bRaiseCanExecuteChanged\b' 'use NotifyCanExecuteChanged()'
scan '\.IsExecuting\b' 'use IsRunning'
scan 'new[[:space:]]+(NavigationService|DialogService|WindowService|OverlayService)[[:space:]]*\(' \
  'construct services through DI, or use IServiceScopeFactory'
scan 'AttachHost[[:space:]]*\(|DetachHost[[:space:]]*\(' 'IOverlayService is now typed: IOverlayHost'
scan 'OverlayHost\.Show[[:space:]]*\(' 'overlays are shown through IOverlayService/IOverlayHost'

say "Hand-written MVVM instead of Keel"
scan 'PropertyChanged[?]?\.Invoke' 'use [Observable] / [DependsOn]'
scan ':[[:space:]]*INotifyPropertyChanged\b' 'derive from BindableBase/ViewModel/Fragment'
scan 'new[[:space:]]+(RelayCommand|AsyncRelayCommand)' 'use [Command]'
scan '\.Wait\(\)|\.Result\b' 'blocking on the UI thread; use async commands'

say "XAML: compiled bindings"
find "$root" -name '*.axaml' -not -path '*/obj/*' -not -path '*/bin/*' 2>/dev/null | while read -r axaml; do
  if grep -q '{Binding' "$axaml" && ! grep -q 'x:DataType' "$axaml"; then
    printf '%s: {Binding} without x:DataType (AVLN2100)\n' "$axaml"
  fi
done

say "Platform APIs called from application code"
scan '\bProtectedData\b' 'use ISecureStore'
scan '\bSecureStorage\b' 'use ISecureStore'
scan '\bNSUserDefaults\b|Android\.Content\.SharedPreferences|\bPreferences\b' 'use ISettingsStore'
scan 'navigator\.(share|onLine|clipboard)|\blocalStorage\b|crypto\.subtle' 'use the Keel port (share/connectivity/storage/secrets)'
scan 'File\.(Read|Write|Open|Delete)' 'use IAppStorage'

say "Trimming"
scan 'Assembly\.Scan|GetTypes\(\)|Activator\.CreateInstance' 'prefer the generated registration and [View]'
scan 'async[[:space:]]+void' 'use FireAndForget or an async command'

say "Done"
printf 'Findings above are candidates, not verdicts: confirm each against references/do-not-write.md.\n'
