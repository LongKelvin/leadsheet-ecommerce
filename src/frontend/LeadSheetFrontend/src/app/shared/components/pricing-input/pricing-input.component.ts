import { Component, Input, Output, EventEmitter, OnInit, OnDestroy, OnChanges, SimpleChanges } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { Subject, takeUntil, debounceTime, distinctUntilChanged, startWith, combineLatest } from 'rxjs';

import { CurrencyService } from '../../../core/services/currency.service';
import { Currency, PricingData, PricingDisplay } from '../../../core/models/currency.models';

/**
 * PricingInputComponent - VND/USD Currency Selection with Discount Support
 * Implements user's specific request for currency selection and discount functionality
 */
@Component({
  selector: 'app-pricing-input',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './pricing-input.component.html',
  styleUrls: ['./pricing-input.component.css']
})
export class PricingInputComponent implements OnInit, OnDestroy, OnChanges {
  @Input() initialPricing?: PricingData;
  @Input() required: boolean = true;
  @Input() showDiscount: boolean = true;
  @Input() showSuggestedPrices: boolean = true;
  @Input() label: string = 'Pricing';

  @Output() pricingChange = new EventEmitter<PricingData>();
  @Output() validityChange = new EventEmitter<boolean>();

  pricingForm: FormGroup;
  currencies: Currency[] = [];
  selectedCurrency: Currency | null = null;
  pricingDisplay: PricingDisplay | null = null;
  suggestedPrices: number[] = [];
  validationError: string | null = null;

  private destroy$ = new Subject<void>();
  private initialDataProcessed = false;

  constructor(
    private fb: FormBuilder,
    private currencyService: CurrencyService
  ) {
    this.pricingForm = this.createPricingForm();
  }

  ngOnInit(): void {
    this.loadCurrencies();
    this.setupFormSubscriptions();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['initialPricing']) {
      const currentValue = changes['initialPricing'].currentValue;
      const previousValue = changes['initialPricing'].previousValue;
      
      // Reset processing flag if the data actually changed
      if (currentValue !== previousValue) {
        this.initialDataProcessed = false;
        
        // If currencies are already loaded, initialize immediately
        if (this.currencies.length > 0 && currentValue) {
          this.initializeWithData();
        }
        // Otherwise, initializeWithData will be called when currencies load
      }
    }
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  /**
   * Set suggested price quickly
   */
  setSuggestedPrice(price: number): void {
    this.pricingForm.patchValue({ price });
  }

  /**
   * Toggle discount section
   */
  toggleDiscount(): void {
    const hasDiscount = this.pricingForm.get('hasDiscount')?.value;
    if (!hasDiscount) {
      this.pricingForm.patchValue({
        discountPercentage: null
      });
    }
  }

  /**
   * Get currency symbol for display
   */
  getCurrencySymbol(): string {
    return this.selectedCurrency?.symbol || '$';
  }

  /**
   * Check if form has validation errors
   */
  hasValidationError(): boolean {
    return !!this.validationError || this.pricingForm.invalid;
  }

  /**
   * Get current pricing data from form
   */
  getCurrentPricingData(): PricingData | null {
    if (this.pricingForm.invalid || !this.selectedCurrency) {
      return null;
    }

    const formValue = this.pricingForm.value;
    const pricingData = {
      price: formValue.price,
      currency: formValue.currencyCode,
      currencyId: formValue.currencyId || this.selectedCurrency.id,
      licenseType: 'personal', // Default license type
      discountPercentage: formValue.hasDiscount ? formValue.discountPercentage : undefined
    };
    
    // Debug logging for currency selection
    console.log('PricingInput - getCurrentPricingData():', {
      formCurrencyCode: formValue.currencyCode,
      formCurrencyId: formValue.currencyId,
      selectedCurrencyCode: this.selectedCurrency?.code,
      selectedCurrencyId: this.selectedCurrency?.id,
      finalPricingData: pricingData
    });
    
    return pricingData;
  }

  private createPricingForm(): FormGroup {
    return this.fb.group({
      currencyCode: ['USD', Validators.required],
      currencyId: [''],
      price: [null, [Validators.required, Validators.min(0)]],
      hasDiscount: [false],
      discountPercentage: [null]
    });
  }

  private loadCurrencies(): void {
    this.currencyService.getActiveCurrencies()
      .pipe(takeUntil(this.destroy$))
      .subscribe(currencies => {
        this.currencies = currencies;
        
        // Initialize with data after currencies are loaded (if we have initial data)
        if (this.initialPricing && !this.initialDataProcessed) {
          this.initializeWithData();
        }
        
        // Set default currency if not already set and no initial data
        if (!this.selectedCurrency && currencies.length > 0 && !this.initialPricing) {
          const defaultCurrency = this.currencyService.getDefaultCurrency();
          const currency = currencies.find(c => c.code === defaultCurrency.code) || currencies[0];
          this.selectCurrency(currency);
        }
      });
  }

  private setupFormSubscriptions(): void {
    // Currency change subscription
    this.pricingForm.get('currencyCode')?.valueChanges
      .pipe(
        takeUntil(this.destroy$),
        distinctUntilChanged()
      )
      .subscribe(currencyCode => {
        console.log('PricingInput - currencyCode valueChanges:', currencyCode);
        const currency = this.currencies.find(c => c.code === currencyCode);
        if (currency) {
          console.log('PricingInput - Found currency object:', currency);
          this.selectCurrency(currency);
        } else {
          console.log('PricingInput - Currency not found in list for code:', currencyCode);
        }
      });

    // Price and discount validation
    combineLatest([
      this.pricingForm.get('price')?.valueChanges.pipe(startWith(null)) || [],
      this.pricingForm.get('hasDiscount')?.valueChanges.pipe(startWith(false)) || [],
      this.pricingForm.get('discountPercentage')?.valueChanges.pipe(startWith(null)) || []
    ]).pipe(
      takeUntil(this.destroy$),
      debounceTime(300)
    ).subscribe(() => {
      this.validateAndCalculateDisplay();
    });

    // Emit pricing changes
    this.pricingForm.valueChanges
      .pipe(
        takeUntil(this.destroy$),
        debounceTime(300)
      )
      .subscribe(() => {
        const pricingData = this.getCurrentPricingData();
        if (pricingData) {
          this.pricingChange.emit(pricingData);
        }
        this.validityChange.emit(this.pricingForm.valid && !this.validationError);
      });
  }

  private selectCurrency(currency: Currency): void {
    this.selectedCurrency = currency;
    this.updateSuggestedPrices();
    
    // Debug logging for currency selection
    console.log('PricingInput - selectCurrency():', {
      currencyCode: currency.code,
      currencyId: currency.id,
      currencyName: currency.name
    });
    
    // Update form currency code and ID if different
    const currentCode = this.pricingForm.get('currencyCode')?.value;
    const currentId = this.pricingForm.get('currencyId')?.value;
    if (currentCode !== currency.code || currentId !== currency.id) {
      console.log('PricingInput - Updating form fields:', {
        fromCode: currentCode,
        toCode: currency.code,
        fromId: currentId,
        toId: currency.id
      });
      this.pricingForm.patchValue({ 
        currencyCode: currency.code,
        currencyId: currency.id
      });
    }
    
    this.validateAndCalculateDisplay();
  }

  private updateSuggestedPrices(): void {
    if (this.selectedCurrency) {
      const ranges = this.currencyService.getSuggestedPriceRanges(this.selectedCurrency);
      this.suggestedPrices = ranges.suggested;
    }
  }

  private validateAndCalculateDisplay(): void {
    this.validationError = null;
    this.pricingDisplay = null;

    const price = this.pricingForm.get('price')?.value;
    const hasDiscount = this.pricingForm.get('hasDiscount')?.value;
    const discountPercentage = this.pricingForm.get('discountPercentage')?.value;

    if (!this.selectedCurrency || !price) {
      return;
    }

    // Validate price for currency
    const validation = this.currencyService.validatePriceForCurrency(price, this.selectedCurrency);
    if (!validation.isValid) {
      this.validationError = validation.error || 'Invalid price';
      return;
    }

    // Validate discount
    if (hasDiscount) {
      if (!discountPercentage || discountPercentage <= 0) {
        this.validationError = 'Discount percentage must be greater than 0';
        return;
      }
      if (discountPercentage >= 100) {
        this.validationError = 'Discount percentage must be less than 100%';
        return;
      }
    }

    // Calculate display
    const pricingData: PricingData = {
      price,
      currency: this.selectedCurrency.code,
      licenseType: 'personal', // Default license type
      discountPercentage: hasDiscount ? discountPercentage : undefined
    };

    this.pricingDisplay = this.currencyService.calculatePricingDisplay(pricingData, this.selectedCurrency);
  }

  private initializeWithData(): void {
    if (!this.initialPricing || this.initialDataProcessed) {
      return;
    }

    // Only proceed if we have currencies loaded
    if (this.currencies.length === 0) {
      return;
    }

    const { price, currency, currencyId, discountPercentage } = this.initialPricing;
    
    console.log('Initializing pricing component with data:', {
      price,
      currency,
      currencyId,
      discountPercentage,
      currenciesLoaded: this.currencies.length
    });
    
    this.pricingForm.patchValue({
      currencyCode: currency || 'USD',
      currencyId: currencyId || '',
      price,
      hasDiscount: !!discountPercentage,
      discountPercentage
    });

    // Find and select the currency - prefer by ID, fallback to code
    let currencyObj: Currency | undefined;
    if (currencyId) {
      currencyObj = this.currencies.find(c => c.id === currencyId);
    }
    if (!currencyObj && currency) {
      currencyObj = this.currencies.find(c => c.code === currency);
    }
    
    if (currencyObj) {
      this.selectCurrency(currencyObj);
      console.log('Selected currency:', currencyObj);
    } else {
      console.warn('No matching currency found for:', { currency, currencyId });
    }
    
    // Mark as processed to avoid re-initialization
    this.initialDataProcessed = true;
    
    // Trigger validation and display calculation
    this.validateAndCalculateDisplay();
  }
}