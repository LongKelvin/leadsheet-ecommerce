export interface Currency {
  id: string;
  code: string;
  name: string;
  symbol: string;
  decimalPlaces: number;
  isActive: boolean;
  createdAt?: Date;
  updatedAt?: Date;
}

export interface CurrencyDto {
  id: string;
  code: string;
  name: string;
  symbol: string;
  decimalPlaces: number;
  isActive: boolean;
  createdAt?: Date;
  updatedAt?: Date;
}

export interface PricingData {
  price: number;
  currency: string;
  currencyId?: string;
  licenseType: string;
  discountPercentage?: number;
  discountStartDate?: Date;
  discountEndDate?: Date;
  finalPrice?: number;
}

export interface PricingDisplay {
  originalPrice: string;
  discountedPrice?: string;
  currency: Currency;
  hasDiscount: boolean;
  discountPercentage?: number;
  savings?: string;
}

export const SUPPORTED_CURRENCIES = {
  VND: {
    code: 'VND',
    name: 'Vietnamese Dong',
    symbol: '₫',
    decimalPlaces: 0
  },
  USD: {
    code: 'USD',
    name: 'US Dollar',
    symbol: '$',
    decimalPlaces: 2
  }
} as const;

export type SupportedCurrencyCode = keyof typeof SUPPORTED_CURRENCIES;