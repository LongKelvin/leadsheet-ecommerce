export interface MessageBoxData {
  title: string;
  message: string;
  type: MessageBoxType;
  icon?: string;
  customData?: any;
  options?: MessageBoxOption[];
  confirmText?: string;
  cancelText?: string;
  showCancel?: boolean;
  width?: string;
  maxWidth?: string;
}

export interface MessageBoxOption {
  label: string;
  value: any;
  icon?: string;
  disabled?: boolean;
  variant?: 'primary' | 'secondary' | 'danger' | 'success' | 'warning';
}

export interface MessageBoxResult {
  confirmed: boolean;
  selectedOption?: any;
  customData?: any;
  inputValue?: string;
}

export type MessageBoxType = 'confirm' | 'alert' | 'delete' | 'warning' | 'success' | 'info' | 'select' | 'input';

export interface ToastData {
  message: string;
  title?: string;
  type: ToastType;
  duration?: number;
  icon?: string;
  action?: ToastAction;
  position?: ToastPosition;
}

export interface ToastAction {
  label: string;
  action: () => void;
}

export type ToastType = 'success' | 'error' | 'warning' | 'info';
export type ToastPosition = 'top-left' | 'top-right' | 'bottom-left' | 'bottom-right' | 'top-center' | 'bottom-center';
