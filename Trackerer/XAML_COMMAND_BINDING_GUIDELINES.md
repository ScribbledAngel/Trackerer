# XAML Command Binding Guidelines for Trackerer

## Critical: CommandParameter Type Safety

### Issue Summary
**Date**: January 2024  
**Impact**: App crash on startup (Android.Runtime.JavaProxyThrowable)  
**Root Cause**: Type mismatch between XAML CommandParameter (string) and ViewModel command signature (int)

---

## The Problem

When using CommunityToolkit.Mvvm's `RelayCommand<T>` or `AsyncRelayCommand<T>`, the command parameter type is **strictly validated during `CanExecute` evaluation**, which happens during page initialization—not just when the command is invoked.

### Example of BROKEN code:
```xml
<!-- ❌ BROKEN: String literal passed to int parameter -->
<Button Command="{Binding ChangeDateCommand}" CommandParameter="-1"/>
```

```csharp
// ViewModel expects int, but XAML provides string
[RelayCommand]
private async Task ChangeDateAsync(int days) { ... }
```

**Result**: `System.ArgumentException: Parameter "parameter" (object) cannot be of type System.String, as the command type requires an argument of type System.Int32`

---

## The Solution

### For Integer Parameters
Use the `{x:Int32}` markup extension:

```xml
<!-- ✅ CORRECT: Explicit integer type -->
<Button Command="{Binding ChangeDateCommand}" CommandParameter="{x:Int32 -1}"/>
<Button Command="{Binding ChangeDateCommand}" CommandParameter="{x:Int32 1}"/>
```

### For Other Numeric Types
```xml
<!-- Double -->
<Button CommandParameter="{x:Double 3.14}"/>

<!-- Float (Single) -->
<Button CommandParameter="{x:Single 2.5}"/>

<!-- Boolean -->
<Button CommandParameter="{x:Boolean True}"/>
```

### For String Parameters
When the command expects a string, no markup extension is needed:

```xml
<!-- ✅ CORRECT: String parameter -->
<Button Command="{Binding ChangePeriodCommand}" CommandParameter="Weekly"/>
```

```csharp
[RelayCommand]
private void ChangePeriod(string period) { ... }
```

### For Complex Object Parameters
Use binding to pass view model instances:

```xml
<!-- ✅ CORRECT: Object binding -->
<Button Command="{Binding EditTaskCommand}" CommandParameter="{Binding .}"/>
```

```csharp
[RelayCommand]
private async Task EditTaskAsync(TaskItemViewModel taskItem) { ... }
```

---

## Quick Reference Table

| ViewModel Parameter Type | XAML CommandParameter Syntax |
|-------------------------|------------------------------|
| `int` | `CommandParameter="{x:Int32 42}"` |
| `double` | `CommandParameter="{x:Double 3.14}"` |
| `bool` | `CommandParameter="{x:Boolean True}"` |
| `string` | `CommandParameter="MyString"` |
| Custom object | `CommandParameter="{Binding .}"` or `CommandParameter="{Binding PropertyName}"` |

---

## Testing Checklist

Before committing XAML changes involving commands:

- [ ] Does the command have a generic parameter (`RelayCommand<T>` or `AsyncRelayCommand<T>`)?
- [ ] Is the `CommandParameter` a literal value (not a binding)?
- [ ] If yes, is the literal value the correct type (using `{x:Int32}`, etc.)?
- [ ] Does the app launch without crashing on the page containing the command?
- [ ] Does the command execute correctly when triggered?

---

## Common Pitfalls

### ❌ Pitfall 1: Numeric Strings
```xml
<!-- WRONG: Will crash with RelayCommand<int> -->
<Button CommandParameter="123"/>
```

### ❌ Pitfall 2: Missing Negative Sign in Markup
```xml
<!-- WRONG: Syntax error -->
<Button CommandParameter="{x:Int32 -1}"/>
<!-- CORRECT: Space before negative number -->
<Button CommandParameter="{x:Int32 -1}"/>
```

### ❌ Pitfall 3: Assuming Type Conversion
CommunityToolkit.Mvvm does **NOT** automatically convert parameter types. If your command expects `int`, you must provide `int`.

---

## Files Fixed in This Project

1. **Trackerer\Views\TasksPage.xaml** (Lines 18, 27)
   - `ChangeDateCommand` with `{x:Int32 -1}` and `{x:Int32 1}`

2. **Trackerer\Views\PhotosPage.xaml** (Lines 18, 27)
   - `ChangeDateCommand` with `{x:Int32 -1}` and `{x:Int32 1}`

---

## Additional Resources

- [MAUI XAML Markup Extensions](https://learn.microsoft.com/en-us/dotnet/maui/xaml/markup-extensions/)
- [CommunityToolkit.Mvvm Commands](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/relaycommand)
- [XAML Type Converters](https://learn.microsoft.com/en-us/dotnet/maui/xaml/type-converters)

---

## When in Doubt

If you're unsure about parameter types, check the ViewModel:

1. Locate the command method (e.g., `ChangeDateAsync`)
2. Check the parameter type in the method signature
3. Use the appropriate XAML markup extension from the table above

**Remember**: Type mismatches will crash during page initialization, not just during command execution!
