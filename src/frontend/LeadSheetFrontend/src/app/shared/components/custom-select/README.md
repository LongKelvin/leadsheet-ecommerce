# Custom Select Component

A reusable, themeable select dropdown component that provides full control over styling and supports both light and dark themes.

## Features

- **Full Theme Support**: Automatically adapts to light/dark themes using CSS variables
- **Keyboard Navigation**: Arrow keys, Enter, Escape, Tab support
- **Accessibility**: ARIA attributes, screen reader friendly
- **Form Integration**: Implements ControlValueAccessor for reactive forms
- **Customizable**: Multiple sizes, error states, disabled states
- **Responsive**: Mobile-friendly design

## Usage

### Basic Usage

```typescript
import { CustomSelectComponent, SelectOption } from '@shared/components/custom-select';

export interface MyComponent {
  options: SelectOption[] = [
    { value: 'option1', label: 'Option 1' },
    { value: 'option2', label: 'Option 2' },
    { value: 'option3', label: 'Option 3', disabled: true }
  ];
}
```

```html
<app-custom-select
  [options]="options"
  formControlName="myField"
  label="Select an option"
  placeholder="Choose..."
  size="md"
></app-custom-select>
```

### With Reactive Forms

```typescript
this.form = this.fb.group({
  status: ['all'],
  genre: [''],
  priority: [{ value: 'high', disabled: true }]
});
```

```html
<form [formGroup]="form">
  <app-custom-select
    id="status-select"
    label="Status"
    [options]="statusOptions"
    formControlName="status"
    [required]="true"
  ></app-custom-select>
</form>
```

## API

### Inputs

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `options` | `SelectOption[]` | `[]` | Array of options to display |
| `placeholder` | `string` | `'Select an option'` | Placeholder text |
| `disabled` | `boolean` | `false` | Whether the select is disabled |
| `size` | `'sm' \| 'md' \| 'lg'` | `'md'` | Size variant |
| `label` | `string` | `''` | Label text |
| `required` | `boolean` | `false` | Whether the field is required |
| `error` | `string` | `''` | Error message to display |
| `id` | `string` | `''` | HTML id attribute |

### Outputs

| Event | Type | Description |
|-------|------|-------------|
| `selectionChange` | `EventEmitter<any>` | Emitted when selection changes |

### SelectOption Interface

```typescript
interface SelectOption {
  value: any;
  label: string;
  disabled?: boolean;
}
```

## Keyboard Navigation

- **Enter/Space**: Open dropdown or select focused option
- **Escape**: Close dropdown
- **Arrow Up/Down**: Navigate options
- **Tab**: Close dropdown and move to next element

## Styling

The component uses CSS variables for theming:

```css
.custom-select-container {
  --theme-bg-card: /* Background color */
  --theme-text-primary: /* Text color */
  --theme-border: /* Border color */
  --theme-accent-primary: /* Accent color */
  /* ... and more */
}
```

## Size Variants

- **Small (`sm`)**: Compact size for dense layouts
- **Medium (`md`)**: Default size for most use cases
- **Large (`lg`)**: Larger size for prominent selects

## Examples

### Filter Dropdown
```html
<app-custom-select
  label="Status Filter"
  [options]="statusOptions"
  formControlName="status"
  size="sm"
  placeholder="All Status"
></app-custom-select>
```

### Required Field with Error
```html
<app-custom-select
  label="Category"
  [options]="categoryOptions"
  formControlName="category"
  [required]="true"
  [error]="getFieldError('category')"
></app-custom-select>
```

### Disabled State
```html
<app-custom-select
  label="Region"
  [options]="regionOptions"
  [disabled]="!userCanSelectRegion"
  formControlName="region"
></app-custom-select>
```
