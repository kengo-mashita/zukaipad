## Summary
- 

## Changes
- 

## Verification Checklist
- [ ] `dotnet build -c Debug -p:Platform=x64` succeeds
- [ ] `dotnet build -c Release -p:Platform=x64` succeeds
- [ ] WinUI 3 constraints respected (`Microsoft.UI.Xaml` only; no `System.Windows` WPF types)
- [ ] Text editing preserves normal typing (single-key tool shortcuts do not hijack `TextBox` input)
- [ ] Manual verification performed (for XAML / pointer / keyboard changes)
