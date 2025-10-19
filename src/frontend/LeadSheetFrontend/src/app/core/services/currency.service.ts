import { Injectable } from '@angular/core';
import { Observable, BehaviorSubject, map, of, catchError } from 'rxjs';
import { Currency, CurrencyDto, PricingData, PricingDisplay, SUPPORTED_CURRENCIES, SupportedCurrencyCode } from '../models/currency.models';
import { CurrenciesApiClient, CurrencyDto as ApiCurrencyDto } from '../../api/reference-data-client';

@Injectable({
  providedIn: 'root'
})
export class CurrencyService {
  private defaultCurrencySubject = new BehaviorSubject<Currency>(this.createDefaultCurrency());
  private currenciesCache = new BehaviorSubject<Currency[]>([]);

  constructor(private currenciesApiClient: CurrenciesApiClient) {
    this.loadCurrencies();
  }

  /**
   * Get all active currencies (primarily VND and USD as requested)
   */
  getActiveCurrencies(): Observable<Currency[]> {
    if (this.currenciesCache.value.length === 0) {
      // Use real API client instead of mock
      return this.currenciesApiClient.getCurrencies(false).pipe(
        map(apiCurrencies => {
          const currencies = apiCurrencies.map(dto => this.mapApiDtoToCurrency(dto));
          const prioritizedCurrencies = this.prioritizeRequestedCurrencies(currencies);
          this.currenciesCache.next(prioritizedCurrencies);
          return prioritizedCurrencies;
        }),
        catchError(error => {
          console.error('Failed to load currencies from API, falling back to mock data:', error);
          const mockCurrencies = this.createMockCurrencies();
          const prioritizedCurrencies = this.prioritizeRequestedCurrencies(mockCurrencies);
          this.currenciesCache.next(prioritizedCurrencies);
          return of(prioritizedCurrencies);
        })
      );
    }
    return this.currenciesCache.asObservable();
  }

  /**
   * Get currency by code (VND, USD, etc.)
   */
  getCurrencyByCode(code: string): Observable<Currency | null> {
    // Try to get from API first
    return this.currenciesApiClient.getCurrencyByCode(code).pipe(
      map(apiDto => this.mapApiDtoToCurrency(apiDto)),
      catchError(error => {
        console.warn(`Failed to fetch currency ${code} from API, searching cached currencies:`, error);
        // Fallback to cached currencies
        return this.getActiveCurrencies().pipe(
          map(currencies => currencies.find(c => c.code === code) || null)
        );
      })
    );
  }

  /**
   * Get default currency (USD)
   */
  getDefaultCurrency(): Currency {
    return this.defaultCurrencySubject.value;
  }

  /**
   * Set user's preferred currency
   */
  setDefaultCurrency(currency: Currency): void {
    this.defaultCurrencySubject.next(currency);
    // Optional: Store in localStorage for persistence
    localStorage.setItem('preferredCurrency', JSON.stringify(currency));
  }

  /**
   * Format price according to currency (VND: no decimals, USD: 2 decimals)
   * Uses actual currency symbol from backend (₫ for VND, $ for USD)
   */
  formatPrice(amount: number, currency: Currency | string): string {
    const currencyData = typeof currency === 'string' 
      ? this.findCurrencyFromSupported(currency)
      : currency;

    // Format the number without currency symbol first
    const formattedNumber = new Intl.NumberFormat('en-US', {
      minimumFractionDigits: currencyData.decimalPlaces,
      maximumFractionDigits: currencyData.decimalPlaces
    }).format(amount);

    // Use our currency symbol from the backend instead of default Intl symbols
    return `${currencyData.symbol}${formattedNumber}`;
  }

  /**
   * Calculate pricing display with discount support
   */
  calculatePricingDisplay(pricingData: PricingData, currency: Currency): PricingDisplay {
    const originalPrice = this.formatPrice(pricingData.price, currency);
    const hasDiscount = !!(pricingData.discountPercentage && pricingData.discountPercentage > 0);

    if (!hasDiscount) {
      return {
        originalPrice,
        currency,
        hasDiscount: false
      };
    }

    const discountAmount = pricingData.price * (pricingData.discountPercentage! / 100);
    const finalPrice = pricingData.price - discountAmount;
    const discountedPrice = this.formatPrice(finalPrice, currency);
    const savings = this.formatPrice(discountAmount, currency);

    return {
      originalPrice,
      discountedPrice,
      currency,
      hasDiscount: true,
      discountPercentage: pricingData.discountPercentage,
      savings
    };
  }

  /**
   * Validate price for currency (e.g., VND should be whole numbers)
   */
  validatePriceForCurrency(price: number, currency: Currency): { isValid: boolean; error?: string } {
    if (price < 0) {
      return { isValid: false, error: 'Price cannot be negative' };
    }

    if (currency.decimalPlaces === 0 && price % 1 !== 0) {
      return { isValid: false, error: `${currency.code} prices must be whole numbers` };
    }

    // VND typically has higher minimum values
    if (currency.code === 'VND' && price > 0 && price < 1000) {
      return { isValid: false, error: 'VND prices should be at least 1,000 ₫' };
    }

    // USD validation
    if (currency.code === 'USD' && price > 999.99) {
      return { isValid: false, error: 'USD prices cannot exceed $999.99' };
    }

    return { isValid: true };
  }

  /**
   * Get suggested price ranges for currency
   */
  getSuggestedPriceRanges(currency: Currency): { min: number; max: number; suggested: number[] } {
    if (currency.code === 'VND') {
      return {
        min: 1000,
        max: 500000,
        suggested: [5000, 10000, 15000, 25000, 50000, 100000]
      };
    } else if (currency.code === 'USD') {
      return {
        min: 0.99,
        max: 999.99,
        suggested: [0.99, 2.99, 4.99, 9.99, 19.99, 49.99]
      };
    }
    
    return {
      min: 0,
      max: 999.99,
      suggested: [1, 5, 10, 25, 50, 100]
    };
  }

  /**
   * Create default USD currency object with proper typing
   */
  private createDefaultCurrency(): Currency {
    return {
      id: 'default-usd',
      code: 'USD',
      name: 'US Dollar',
      symbol: '$',
      decimalPlaces: 2,
      isActive: true,
      createdAt: new Date(),
      updatedAt: new Date()
    };
  }

  /**
   * Create mock currencies for VND and USD prioritization
   */
  private createMockCurrencies(): Currency[] {
    return [
      this.createDefaultCurrency(),
      {
        id: 'default-vnd',
        code: 'VND',
        name: 'Vietnamese Dong',
        symbol: '₫',
        decimalPlaces: 0,
        isActive: true,
        createdAt: new Date(),
        updatedAt: new Date()
      }
    ];
  }

  /**
   * Find currency from supported currencies constant
   */
  private findCurrencyFromSupported(code: string): Currency {
    const supportedCurrency = SUPPORTED_CURRENCIES[code as SupportedCurrencyCode];
    if (supportedCurrency) {
      return {
        id: `supported-${code.toLowerCase()}`,
        code: supportedCurrency.code,
        name: supportedCurrency.name,
        symbol: supportedCurrency.symbol,
        decimalPlaces: supportedCurrency.decimalPlaces,
        isActive: true,
        createdAt: new Date(),
        updatedAt: new Date()
      };
    }
    return this.createDefaultCurrency();
  }

  private async loadCurrencies(): Promise<void> {
    try {
      // Load from localStorage if available
      const stored = localStorage.getItem('preferredCurrency');
      if (stored) {
        const currency = JSON.parse(stored);
        this.defaultCurrencySubject.next(currency);
      }
    } catch (error) {
      console.warn('Failed to load stored currency preference:', error);
    }
  }

  /**
   * Map API DTO to frontend Currency model
   */
  private mapApiDtoToCurrency(dto: ApiCurrencyDto): Currency {
    return {
      id: dto.id || '',
      code: dto.code || '',
      name: dto.name || '',
      symbol: dto.symbol || '',
      decimalPlaces: dto.decimalPlaces || 2,
      isActive: dto.isActive ?? true,
      createdAt: dto.createdAt || new Date(),
      updatedAt: dto.updatedAt || new Date()
    };
  }

  /**
   * Map frontend CurrencyDto to Currency model (for backward compatibility)
   */
  private mapDtoToCurrency(dto: CurrencyDto): Currency {
    return {
      id: dto.id,
      code: dto.code,
      name: dto.name,
      symbol: dto.symbol,
      decimalPlaces: dto.decimalPlaces,
      isActive: dto.isActive,
      createdAt: dto.createdAt,
      updatedAt: dto.updatedAt
    };
  }

  /**
   * Prioritize VND and USD as requested by user
   */
  private prioritizeRequestedCurrencies(currencies: Currency[]): Currency[] {
    const vnd = currencies.find(c => c.code === 'VND');
    const usd = currencies.find(c => c.code === 'USD');
    const others = currencies.filter(c => c.code !== 'VND' && c.code !== 'USD');

    const prioritized = [];
    if (usd) prioritized.push(usd); // USD first as default
    if (vnd) prioritized.push(vnd); // VND second as specifically requested
    prioritized.push(...others);

    return prioritized;
  }
}