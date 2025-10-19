import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators, FormsModule } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { BehaviorSubject, Observable, Subject, of, map, combineLatest } from 'rxjs';
import { takeUntil, switchMap, finalize, catchError, take } from 'rxjs/operators';
import { LeadsheetService } from '../../../../core/services/leadsheet.service';
import { LeadsheetUploadService } from '../../../../core/services/file-upload.service';
import { AuthService } from '../../../../core/services/auth.service';
import { FileViewerService } from '../../../../core/services/file-viewer.service';
import { NotificationService } from '../../../../core/services/notification.service';
import { CurrencyService } from '../../../../core/services/currency.service';
import { LeadSheetDto, FileUploadResult, UpdateLeadSheetRequest } from '../../../../core/models/leadsheet.models';
import { DifficultyLevelService, DifficultyLevel } from '../../../../core/services/difficulty-level.service';
import { Currency, PricingData, PricingDisplay } from '../../../../core/models/currency.models';
import { PricingInputComponent } from '../../../../shared/components/pricing-input/pricing-input.component';


import { GenresApiClient, MusicalKeysApiClient, MusiciansApiClient } from '../../../../api/reference-data-client';
import { GenreDto, MusicalKeyDto, MusicianDto, CreateMusicianCommand } from '../../../../api/reference-data-client';

interface UploadedFiles {
  pdf: File | null;
  audio: File | null;
}

interface UploadProgress {
  pdf: number | null;
  audio: number | null;
}

interface UploadErrors {
  pdf: string | null;
  audio: string | null;
}

type EditStep = 'form' | 'upload' | 'complete';

interface EditSubmissionState {
  currentStep: EditStep;
  progress: number;
  isSubmitting: boolean;
  error: string | null;
  success: boolean;
}

@Component({
  selector: 'app-leadsheet-edit',
  standalone: true,
  templateUrl: './leadsheet-edit.component.html',
  styleUrls: ['./leadsheet-edit.component.css'],
  imports: [CommonModule, ReactiveFormsModule, FormsModule, PricingInputComponent],
})
export class LeadsheetEditComponent implements OnInit, OnDestroy {
  private destroy$ = new Subject<void>();
  private submissionStateSubject = new BehaviorSubject<EditSubmissionState>({
    currentStep: 'form',
    progress: 0,
    isSubmitting: false,
    error: null,
    success: false
  });


  leadsheetForm: FormGroup;
  submissionState$ = this.submissionStateSubject.asObservable();


  originalLeadsheet: LeadSheetDto | null = null;
  leadsheetId: string | null = null;


  genres$: Observable<GenreDto[]>;
  musicalKeys$: Observable<MusicalKeyDto[]>;
  composers$: Observable<MusicianDto[]>;
  arrangers$: Observable<MusicianDto[]>;
  
  // Search functionality
  composerSearchTerm = '';
  arrangerSearchTerm = '';
  filteredComposers$?: Observable<MusicianDto[]>;
  filteredArrangers$?: Observable<MusicianDto[]>;
  

  showComposerDropdown = false;
  showArrangerDropdown = false;
  private dropdownHideTimeout: any;
  

  showCreateMusicianModal = false;
  createMusicianType: 'composer' | 'arranger' = 'composer';
  isCreatingMusician = false;
  

  musicianName = '';
  musicianBio = '';
  musicianNationality = '';
  

  createMusicianForm: any = { valid: true };


  // Pricing data
  currentPricing: PricingData | null = null;
  pricingValid = false;
  currentCurrencyId: string = ''; // Store current currency ID for pricing component
  
  difficultyLevels: DifficultyLevel[] = [];


  uploadedFiles: UploadedFiles = { pdf: null, audio: null };
  uploadProgress: UploadProgress = { pdf: null, audio: null };
  uploadErrors: UploadErrors = { pdf: null, audio: null };
  isDragOver = false;


  isLoading = true;
  isUpdating = false;
  isUploading = false;


  currentPdfFile: {
    fileId: string;
    fileName: string;
    fileSize: number;
    downloadUrl?: string;
  } | null = null;

  constructor(
    private fb: FormBuilder,
    private router: Router,
    private route: ActivatedRoute,
    private leadsheetService: LeadsheetService,
    private uploadService: LeadsheetUploadService,
    private authService: AuthService,
    private fileViewerService: FileViewerService,
    private notificationService: NotificationService,
    public currencyService: CurrencyService,
    private genresApi: GenresApiClient,
    private musicalKeysApi: MusicalKeysApiClient,
    private musiciansApi: MusiciansApiClient,
    private difficultyLevelService: DifficultyLevelService
  ) {
    this.leadsheetForm = this.createForm();
    
    this.genres$ = this.genresApi.getGenres(false);
    this.musicalKeys$ = this.musicalKeysApi.getMusicalKeys(false);
    
    const allMusicians$ = this.musiciansApi.getMusicians(false);
    this.composers$ = allMusicians$;
    this.arrangers$ = allMusicians$;
    this.filteredComposers$ = allMusicians$;
    this.filteredArrangers$ = allMusicians$;
    this.difficultyLevels = this.difficultyLevelService.getDifficultyLevels();
  }

  ngOnInit(): void {
    this.leadsheetId = this.route.snapshot.paramMap.get('id');

    if (!this.leadsheetId) {
      this.router.navigate(['/leadsheets']);
      return;
    }

    this.loadLeadsheet();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
    
    if (this.dropdownHideTimeout) {
      clearTimeout(this.dropdownHideTimeout);
    }
  }

  private createForm(): FormGroup {
    return this.fb.group({
      title: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(255)]],
      composer: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(255)]],
      composerId: ['', [Validators.required]],
      arranger: [''],
      arrangerId: [''],
      genreId: ['', [Validators.required]],
      musicalKeyId: ['', [Validators.required]],
      difficulty: ['', Validators.required],
      tempo: [null, [Validators.min(40), Validators.max(300)]],
      description: ['', [Validators.maxLength(1000)]]
    });
  }

  private loadLeadsheet(): void {
    if (!this.leadsheetId) return;

    this.isLoading = true;

    this.leadsheetService.getLeadsheet(this.leadsheetId)
      .pipe(
        takeUntil(this.destroy$),
        finalize(() => this.isLoading = false)
      )
      .subscribe({
        next: (leadsheet: LeadSheetDto) => {
          this.originalLeadsheet = leadsheet;
          this.populateFormWithReferenceData(leadsheet);
          this.loadCurrentPdfInfo(leadsheet);
        },
        error: (error: any) => {
          console.error('Error loading leadsheet:', error);
          this.updateSubmissionState({ error: 'Failed to load leadsheet. Please try again.' });

          setTimeout(() => this.router.navigate(['/leadsheets']), 3000);
        }
      });
  }

  private populateFormWithReferenceData(leadsheet: LeadSheetDto): void {
    combineLatest([
      this.composers$.pipe(catchError(err => {
        console.error('Failed to load composers:', err);
        return of([]);
      })),
      this.genres$.pipe(catchError(err => {
        console.error('Failed to load genres:', err);
        return of([]);
      })),
      this.musicalKeys$.pipe(catchError(err => {
        console.error('Failed to load musical keys:', err);
        return of([]);
      }))
    ]).pipe(
      take(1),
      takeUntil(this.destroy$)
    ).subscribe(([composers, genres, musicalKeys]) => {
      if (composers.length === 0 && genres.length === 0 && musicalKeys.length === 0) {
        this.updateSubmissionState({ 
          error: 'Failed to load reference data. Please refresh the page and try again.' 
        });
        return;
      }
      
      this.populateForm(leadsheet, composers, genres, musicalKeys);
    });
  }

  private populateForm(leadsheet: LeadSheetDto, composers: MusicianDto[], genres: GenreDto[], musicalKeys: MusicalKeyDto[]): void {
    let composerId = this.validateGuid(leadsheet.composerId);
    let composerName = leadsheet.composerName || leadsheet.composer || '';
    let genreId = this.validateGuid(leadsheet.genreId);
    let genreName = leadsheet.genreName || leadsheet.genre || '';
    let musicalKeyId = this.validateGuid(leadsheet.musicalKeyId);
    let musicalKeyName = leadsheet.musicalKeyName || leadsheet.keySignature || '';
    let arrangerId = this.validateGuid(leadsheet.arrangerId);
    let arrangerName = leadsheet.arrangerName || leadsheet.arranger || '';

    // Validate composer
    if (composerId) {
      const foundComposer = composers.find(c => c.id === composerId);
      if (foundComposer) {
        composerName = foundComposer.name || composerName;
      } else {
        if (composerName) {
          const fallbackComposer = composers.find(c => 
            c.name?.toLowerCase().trim() === composerName.toLowerCase().trim()
          );
          if (fallbackComposer && fallbackComposer.id) {
            composerId = fallbackComposer.id;
          } else {
            composerId = null;
          }
        }
      }
    } else if (composerName) {
      const foundComposer = composers.find(c => 
        c.name?.toLowerCase().trim() === composerName.toLowerCase().trim()
      );
      if (foundComposer && foundComposer.id) {
        composerId = foundComposer.id;
      }
    }

    // Validate genre
    if (genreId) {
      const foundGenre = genres.find(g => g.id === genreId);
      if (foundGenre) {
        genreName = foundGenre.name || genreName;
      } else {
        if (genreName) {
          const fallbackGenre = genres.find(g => 
            g.name?.toLowerCase().trim() === genreName.toLowerCase().trim()
          );
          if (fallbackGenre && fallbackGenre.id) {
            genreId = fallbackGenre.id;
          } else {
            genreId = null;
          }
        }
      }
    } else if (genreName) {
      const foundGenre = genres.find(g => 
        g.name?.toLowerCase().trim() === genreName.toLowerCase().trim()
      );
      if (foundGenre && foundGenre.id) {
        genreId = foundGenre.id;
      }
    }

    // Validate musical key
    if (musicalKeyId) {
      const foundKey = musicalKeys.find(k => k.id === musicalKeyId);
      if (foundKey) {
        musicalKeyName = foundKey.name || musicalKeyName;
      } else {
        if (musicalKeyName) {
          const fallbackKey = musicalKeys.find(k => 
            k.name?.toLowerCase().trim() === musicalKeyName.toLowerCase().trim()
          );
          if (fallbackKey && fallbackKey.id) {
            musicalKeyId = fallbackKey.id;
          } else {
            musicalKeyId = null;
          }
        }
      }
    } else if (musicalKeyName) {
      const foundKey = musicalKeys.find(k => 
        k.name?.toLowerCase().trim() === musicalKeyName.toLowerCase().trim()
      );
      if (foundKey && foundKey.id) {
        musicalKeyId = foundKey.id;
      }
    }

    // Validate arranger
    if (arrangerId) {
      const foundArranger = composers.find(c => c.id === arrangerId);
      if (foundArranger) {
        arrangerName = foundArranger.name || arrangerName;
      } else {
        if (arrangerName) {
          const fallbackArranger = composers.find(c => 
            c.name?.toLowerCase().trim() === arrangerName.toLowerCase().trim()
          );
          if (fallbackArranger && fallbackArranger.id) {
            arrangerId = fallbackArranger.id;
          } else {
            arrangerId = null;
          }
        }
      }
    } else if (arrangerName) {
      const foundArranger = composers.find(c => 
        c.name?.toLowerCase().trim() === arrangerName.toLowerCase().trim()
      );
      if (foundArranger && foundArranger.id) {
        arrangerId = foundArranger.id;
      }
    }

    let difficultyValue = 1;
    if (typeof leadsheet.difficulty === 'number') {
      difficultyValue = leadsheet.difficulty;
    } else if (typeof leadsheet.difficulty === 'string') {

      const foundDifficulty = this.difficultyLevels.find(d => 
        d.label.toLowerCase() === leadsheet.difficulty.toLowerCase()
      );
      difficultyValue = foundDifficulty ? foundDifficulty.value : 1;
    }
    const formValues = {
      title: leadsheet.title || '',
      composer: composerName,
      composerId: composerId || '',
      arranger: arrangerName,
      arrangerId: arrangerId || '',
      genreId: genreId || '',
      musicalKeyId: musicalKeyId || '',
      difficulty: difficultyValue,
      tempo: leadsheet.tempo || null,
      price: leadsheet.price || 0,
      description: leadsheet.description || ''
    };
    
    const missingData = [];
    if (!formValues.composerId) missingData.push('Composer ID');
    if (!formValues.genreId) missingData.push('Genre ID');
    if (!formValues.musicalKeyId) missingData.push('Musical Key ID');
    
    if (missingData.length > 0) {
      this.updateSubmissionState({
        error: `Missing reference data: ${missingData.join(', ')}. Please refresh the page.`
      });
    }
    this.leadsheetForm.patchValue(formValues);
    this.composerSearchTerm = composerName;
    this.arrangerSearchTerm = arrangerName;
    
    // Initialize pricing data from leadsheet
    this.initializePricingFromLeadsheet(leadsheet);
  }

  /**
   * Initialize pricing component with existing leadsheet data
   */
  private initializePricingFromLeadsheet(leadsheet: LeadSheetDto): void {
    if (leadsheet.price !== undefined && leadsheet.price > 0) {
      // Use currency information from the backend DTO
      const currencyCode = leadsheet.currency || 'USD';
      const currencyId = leadsheet.currencyInfo?.id || '';
      
      // Initialize pricing immediately with backend data
      this.currentPricing = {
        price: leadsheet.price,
        currency: currencyCode,
        currencyId: currencyId,
        licenseType: leadsheet.licenseType || 'personal'
      };
      
      this.currentCurrencyId = currencyId;
      this.pricingValid = true;
      
      // Load currencies to ensure the currency selector has all options
      // and update currencyId if it's missing
      this.currencyService.getActiveCurrencies()
        .pipe(take(1))
        .subscribe(currencies => {
          if (!currencyId && this.currentPricing) {
            const foundCurrency = currencies.find(c => c.code === currencyCode);
            if (foundCurrency) {
              this.currentPricing = {
                ...this.currentPricing,
                currencyId: foundCurrency.id
              };
              this.currentCurrencyId = foundCurrency.id;
            }
          }
        });
    } else {
      // Set default pricing
      this.currencyService.getActiveCurrencies()
        .pipe(take(1))
        .subscribe(currencies => {
          const defaultCurrency = currencies.find(c => c.code === 'USD') || currencies[0];
          
          this.currentPricing = {
            price: 0,
            currency: defaultCurrency.code,
            currencyId: defaultCurrency.id,
            licenseType: 'personal'
          };
          
          this.currentCurrencyId = defaultCurrency.id;
          this.pricingValid = false;
        });
    }
  }

  /**
   * Handle pricing changes from PricingInputComponent
   */
  onPricingChange(pricingData: PricingData): void {
    this.currentPricing = pricingData;
  }

  /**
   * Handle pricing validity changes
   */
  onPricingValidityChange(isValid: boolean): void {
    this.pricingValid = isValid;
  }

  private validateGuid(guid: string | undefined | null): string | null {
    if (!guid || guid === '00000000-0000-0000-0000-000000000000') {
      return null;
    }

    const guidRegex = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
    return guidRegex.test(guid) ? guid : null;
  }





  private loadCurrentPdfInfo(leadsheet: LeadSheetDto): void {
    if (leadsheet.mainFileId) {
      this.currentPdfFile = {
        fileId: leadsheet.mainFileId,
        fileName: `${leadsheet.title}.pdf`,
        fileSize: 0
      };
    }
  }


  isFieldInvalid(fieldName: string): boolean {
    const field = this.leadsheetForm.get(fieldName);
    return !!(field && field.invalid && (field.dirty || field.touched));
  }

  getFieldError(fieldName: string): string {
    const field = this.leadsheetForm.get(fieldName);
    if (field && field.errors && (field.dirty || field.touched)) {
      if (field.errors['required']) {
        return `${fieldName} is required`;
      }
      if (field.errors['minlength']) {
        return `${fieldName} is too short`;
      }
      if (field.errors['maxlength']) {
        return `${fieldName} is too long`;
      }
      if (field.errors['min']) {
        return `${fieldName} value is too low`;
      }
      if (field.errors['max']) {
        return `${fieldName} value is too high`;
      }
    }
    return '';
  }

  validateFormBeforeSubmit(): boolean {
    this.leadsheetForm.markAllAsTouched();
    
    const errors = [];
    
    // Form validation
    if (!this.leadsheetForm.value.title?.trim()) {
      errors.push('Title is required');
    }
    if (!this.leadsheetForm.value.composerId) {
      errors.push('Composer selection is required');
    }
    if (!this.leadsheetForm.value.genreId) {
      errors.push('Genre selection is required');
    }
    if (!this.leadsheetForm.value.musicalKeyId) {
      errors.push('Musical key selection is required');
    }
    
    // Pricing validation
    if (!this.currentPricing || !this.pricingValid) {
      errors.push('Valid pricing information is required');
    }
    
    if (errors.length > 0) {
      this.updateSubmissionState({
        error: `Please fix the following errors: ${errors.join(', ')}`
      });
      return false;
    }
    
    return true;
  }

  // Step management
  getStepClasses(step: EditStep): { [key: string]: boolean } {
    const currentStep = this.submissionStateSubject.value.currentStep;
    const stepOrder: EditStep[] = ['form', 'upload', 'complete'];
    const currentIndex = stepOrder.indexOf(currentStep);
    const stepIndex = stepOrder.indexOf(step);

    return {
      'step-active': currentStep === step,
      'step-completed': stepIndex < currentIndex,
      'step-pending': stepIndex > currentIndex
    };
  }

  private updateSubmissionState(updates: Partial<EditSubmissionState>): void {
    const currentState = this.submissionStateSubject.value;
    this.submissionStateSubject.next({ ...currentState, ...updates });
  }

  // Form submission
  onSubmit(): void {
    // Use improved validation method
    if (!this.validateFormBeforeSubmit()) {
      return;
    }

    // Check if any changes were made
    if (!this.hasFormChanges() && !this.uploadedFiles.pdf) {
      this.updateSubmissionState({
        error: 'No changes detected. Please modify some fields or upload a new file.'
      });
      return;
    }

    this.updateSubmissionState({
      currentStep: 'upload',
      progress: 33,
      error: null
    });
  }

  private hasFormChanges(): boolean {
    if (!this.originalLeadsheet) return true;

    const formValues = this.leadsheetForm.value;
    const pricingChanged = this.currentPricing ? 
      (this.currentPricing.price !== this.originalLeadsheet.price ||
       this.currentPricing.currency !== 'USD') // Default currency comparison
      : false;
       
    return (
      formValues.title !== this.originalLeadsheet.title ||
      formValues.composer !== (this.originalLeadsheet.composerName || this.originalLeadsheet.composer) ||
      formValues.arranger !== (this.originalLeadsheet.arrangerName || this.originalLeadsheet.arranger) ||
      formValues.genreId !== this.originalLeadsheet.genreId ||
      formValues.musicalKeyId !== this.originalLeadsheet.musicalKeyId ||
      formValues.difficulty !== this.originalLeadsheet.difficulty ||
      formValues.tempo !== this.originalLeadsheet.tempo ||
      formValues.description !== this.originalLeadsheet.description ||
      pricingChanged
    );
  }

  // File upload handling
  onFileSelected(event: Event, fileType: 'pdf' | 'audio'): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      this.handleFileSelection(input.files[0], fileType);
    }
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = true;
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = false;
  }

  onDrop(event: DragEvent, fileType: 'pdf' | 'audio'): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = false;

    const files = event.dataTransfer?.files;
    if (files && files.length > 0) {
      this.handleFileSelection(files[0], fileType);
    }
  }

  private handleFileSelection(file: File, fileType: 'pdf' | 'audio'): void {
    // Clear previous errors
    this.uploadErrors[fileType] = null;

    // Validate file type and size
    const validation = this.validateFile(file, fileType);
    if (!validation.isValid) {
      this.uploadErrors[fileType] = validation.error || 'Invalid file';
      return;
    }

    // Store the file
    this.uploadedFiles[fileType] = file;
    this.uploadProgress[fileType] = null;
  }

  private validateFile(file: File, fileType: 'pdf' | 'audio'): { isValid: boolean; error?: string } {
    if (fileType === 'pdf') {
      if (!file.type.includes('pdf')) {
        return { isValid: false, error: 'Please select a PDF file.' };
      }
      if (file.size > 10 * 1024 * 1024) { // 10MB
        return { isValid: false, error: 'PDF file must be smaller than 10MB.' };
      }
    } else if (fileType === 'audio') {
      const allowedTypes = ['audio/mpeg', 'audio/wav', 'audio/ogg', 'audio/mp4'];
      if (!allowedTypes.some(type => file.type.includes(type))) {
        return { isValid: false, error: 'Please select an audio file (MP3, WAV, or OGG).' };
      }
      if (file.size > 50 * 1024 * 1024) { // 50MB
        return { isValid: false, error: 'Audio file must be smaller than 50MB.' };
      }
    }

    return { isValid: true };
  }

  removeFile(fileType: 'pdf' | 'audio'): void {
    this.uploadedFiles[fileType] = null;
    this.uploadProgress[fileType] = null;
    this.uploadErrors[fileType] = null;
  }

  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }

  // Helper methods for template conditions
  shouldShowCreateComposerOption(): boolean {
    return !!(this.composerSearchTerm && this.filteredComposers$);
  }

  shouldShowCreateArrangerOption(): boolean {
    return !!(this.arrangerSearchTerm && this.filteredArrangers$);
  }

  // Difficulty level helper methods
  getDifficultyLabel(value: number): string {
    return this.difficultyLevelService.getDifficultyLabel(value);
  }

  getDifficultyDescription(value: number): string {
    return this.difficultyLevelService.getDifficultyDescription(value);
  }

  // Search functionality
  onComposerSearch(searchTerm: string): void {
    this.composerSearchTerm = searchTerm;
    this.showComposerDropdown = searchTerm.length > 0;
    this.leadsheetForm.patchValue({ composer: searchTerm });
    this.filteredComposers$ = this.composers$.pipe(
      map(musicians => this.filterMusicians(musicians, searchTerm))
    );
  }

  onArrangerSearch(searchTerm: string): void {
    this.arrangerSearchTerm = searchTerm;
    this.showArrangerDropdown = searchTerm.length > 0;
    this.leadsheetForm.patchValue({ arranger: searchTerm });
    this.filteredArrangers$ = this.arrangers$.pipe(
      map(musicians => this.filterMusicians(musicians, searchTerm))
    );
  }

  private filterMusicians(musicians: MusicianDto[], searchTerm: string): MusicianDto[] {
    if (!searchTerm.trim()) {
      return musicians;
    }
    
    return musicians.filter(musician => 
      musician.name?.toLowerCase().includes(searchTerm.toLowerCase()) ?? false
    );
  }

  hideComposerDropdownDelayed(): void {
    this.dropdownHideTimeout = setTimeout(() => {
      this.showComposerDropdown = false;
    }, 200);
  }

  hideArrangerDropdownDelayed(): void {
    this.dropdownHideTimeout = setTimeout(() => {
      this.showArrangerDropdown = false;
    }, 200);
  }

  onComposerSelect(composer: MusicianDto): void {
    if (composer.id && composer.name) {
      this.leadsheetForm.patchValue({ 
        composer: composer.name,
        composerId: composer.id 
      });
      this.composerSearchTerm = composer.name;
      this.filteredComposers$ = this.composers$.pipe(map(() => []));
      if (this.dropdownHideTimeout) {
        clearTimeout(this.dropdownHideTimeout);
      }
      this.showComposerDropdown = false;
      this.leadsheetForm.get('composerId')?.setErrors(null);
    }
  }

  onArrangerSelect(arranger: MusicianDto): void {
    if (arranger.id && arranger.name) {
      this.leadsheetForm.patchValue({ 
        arranger: arranger.name,
        arrangerId: arranger.id 
      });
      this.arrangerSearchTerm = arranger.name;
      this.filteredArrangers$ = this.arrangers$.pipe(map(() => []));
      if (this.dropdownHideTimeout) {
        clearTimeout(this.dropdownHideTimeout);
      }
      this.showArrangerDropdown = false;
    }
  }

  // Create new musician functionality
  showCreateComposerModal(): void {
    this.createMusicianType = 'composer';
    this.musicianName = this.composerSearchTerm;
    this.musicianBio = '';
    this.musicianNationality = '';
    this.showCreateMusicianModal = true;
  }

  showCreateArrangerModal(): void {
    this.createMusicianType = 'arranger';
    this.musicianName = this.arrangerSearchTerm;
    this.musicianBio = '';
    this.musicianNationality = '';
    this.showCreateMusicianModal = true;
  }

  hideCreateMusicianModal(): void {
    this.showCreateMusicianModal = false;
    this.isCreatingMusician = false;
  }

  async createNewMusician(musicianData: { name: string; bio?: string; nationality?: string }): Promise<void> {
    this.isCreatingMusician = true;
    
    try {
      const command = new CreateMusicianCommand({
        name: musicianData.name,
        bio: musicianData.bio,
        nationality: musicianData.nationality,
        isComposer: this.createMusicianType === 'composer',
        isArranger: this.createMusicianType === 'arranger',
        isProducer: false
      });

      const newMusician = await this.musiciansApi.createMusician(command).toPromise();
      
      if (newMusician && newMusician.name) {
        if (this.createMusicianType === 'composer') {
          this.leadsheetForm.patchValue({ composer: newMusician.name });
          this.composerSearchTerm = newMusician.name;
        } else {
          this.leadsheetForm.patchValue({ arranger: newMusician.name });
          this.arrangerSearchTerm = newMusician.name;
        }
        const allMusicians$ = this.musiciansApi.getMusicians(false);
        this.composers$ = allMusicians$;
        this.arrangers$ = allMusicians$;
        this.filteredComposers$ = allMusicians$;
        this.filteredArrangers$ = allMusicians$;
        
        this.notificationService.showSuccess(`${this.createMusicianType} created successfully!`);
        this.hideCreateMusicianModal();
      }
    } catch (error) {
      console.error('Error creating musician:', error);
      this.notificationService.showError('Failed to create musician. Please try again.');
    } finally {
      this.isCreatingMusician = false;
    }
  }

  // File upload and update process
  uploadFiles(): void {
    if (!this.leadsheetId) return;

    this.isUploading = true;
    this.updateSubmissionState({ progress: 66 });
    if (!this.uploadedFiles.pdf) {
      this.updateLeadsheetMetadata();
      return;
    }

    // Simulate upload progress for new PDF
    this.simulateUploadProgress('pdf').then(() => {
      this.updateLeadsheetWithNewFile();
    }).catch((error) => {
      this.uploadErrors.pdf = error.message;
      this.isUploading = false;
      this.updateSubmissionState({
        error: 'Failed to upload PDF file. Please try again.',
        progress: 33
      });
    });
  }

  private simulateUploadProgress(fileType: 'pdf' | 'audio'): Promise<void> {
    return new Promise((resolve, reject) => {
      let progress = 0;
      const interval = setInterval(() => {
        progress += Math.random() * 15;
        this.uploadProgress[fileType] = Math.min(Math.round(progress), 95);

        if (progress >= 95) {
          clearInterval(interval);
          this.uploadProgress[fileType] = 100;
          setTimeout(() => resolve(), 500);
        }
      }, 200);
      setTimeout(() => {
        if (Math.random() < 0.05) {
          clearInterval(interval);
          reject(new Error('Upload failed. Please try again.'));
        }
      }, 1000);
    });
  }

  private updateLeadsheetMetadata(): void {
    if (!this.leadsheetId) return;

    const formValue = this.leadsheetForm.value;
    if (!formValue.title?.trim()) {
      this.updateSubmissionState({
        error: 'Title is required.',
        progress: 33
      });
      return;
    }

    if (!formValue.composerId || !this.validateGuid(formValue.composerId)) {
      this.updateSubmissionState({
        error: 'Please select a valid composer.',
        progress: 33
      });
      return;
    }

    if (!formValue.genreId || !this.validateGuid(formValue.genreId)) {
      this.updateSubmissionState({
        error: 'Please select a valid genre.',
        progress: 33
      });
      return;
    }

    if (!formValue.musicalKeyId || !this.validateGuid(formValue.musicalKeyId)) {
      this.updateSubmissionState({
        error: 'Please select a valid musical key.',
        progress: 33
      });
      return;
    }

    // Validate pricing data
    if (!this.currentPricing || !this.pricingValid) {
      this.updateSubmissionState({
        error: 'Please provide valid pricing information.',
        progress: 33
      });
      return;
    }
    const updateData: UpdateLeadSheetRequest = {
      title: formValue.title.trim(),
      composer: formValue.composer || '', // Display name for UI
      composerId: formValue.composerId, // Required musician ID
      arranger: formValue.arranger || '', // Display name for UI
      arrangerId: formValue.arrangerId || undefined, // Optional musician ID
      genreId: formValue.genreId,
      musicalKeyId: formValue.musicalKeyId,
      difficulty: formValue.difficulty || 'beginner',
      tempo: formValue.tempo || undefined,
      price: this.currentPricing?.price || 0, // Use pricing from PricingInputComponent
      description: formValue.description?.trim() || undefined,
      timeSignature: formValue.timeSignature || undefined,
      tags: formValue.tags || []
    };

    this.leadsheetService.updateLeadsheet(this.leadsheetId, updateData)
      .pipe(
        takeUntil(this.destroy$),
        finalize(() => {
          this.isUploading = false;
        })
      )
      .subscribe({
        next: (updatedLeadsheet: LeadSheetDto) => {
          this.originalLeadsheet = updatedLeadsheet;
          this.updateSubmissionState({
            currentStep: 'complete',
            progress: 100,
            success: true,
            error: null
          });
        },
        error: (error: any) => {
          console.error('Error updating leadsheet:', error);
          let errorMessage = 'Failed to update leadsheet. Please try again.';
          if (error.error && error.error.errors) {
            const validationErrors = [];
            for (const [field, messages] of Object.entries(error.error.errors)) {
              if (Array.isArray(messages)) {
                validationErrors.push(`${field}: ${messages.join(', ')}`);
              }
            }
            if (validationErrors.length > 0) {
              errorMessage = `Validation errors: ${validationErrors.join('; ')}`;
            }
          }
          
          this.updateSubmissionState({
            error: errorMessage,
            progress: 33
          });
        }
      });
  }

  private updateLeadsheetWithNewFile(): void {
    if (!this.leadsheetId || !this.uploadedFiles.pdf || !this.currentPdfFile?.fileId) return;

    // Use the upload service to replace the file
    this.uploadService.replaceLeadsheetFile(
      this.leadsheetId,
      this.uploadedFiles.pdf,
      this.currentPdfFile.fileId
    )
    .pipe(
      takeUntil(this.destroy$),
      finalize(() => {
        this.isUploading = false;
      })
    )
    .subscribe({
      next: (uploadResult: FileUploadResult) => {
        // Update current file info with new details
        this.currentPdfFile = {
          fileId: uploadResult.fileId,
          fileName: uploadResult.fileName,
          fileSize: uploadResult.size,
          downloadUrl: uploadResult.downloadUrl
        };
        this.updateLeadsheetMetadata();
      },
      error: (error: any) => {
        console.error('File replacement failed:', error);
        this.uploadErrors.pdf = error.message || 'File replacement failed';
        this.updateSubmissionState({
          error: 'Failed to replace PDF file. Please try again.',
          progress: 33
        });
      }
    });
  }

  // Navigation methods
  goBackToForm(): void {
    this.updateSubmissionState({
      currentStep: 'form',
      progress: 0,
      error: null
    });
  }

  cancel(): void {
    if (confirm('Are you sure you want to cancel? All unsaved changes will be lost.')) {
      this.router.navigate(['/leadsheets']);
    }
  }

  editAnother(): void {
    this.router.navigate(['/leadsheets']);
  }

  viewLeadsheet(): void {
    if (this.leadsheetId) {
      this.router.navigate(['/leadsheets', this.leadsheetId]);
    }
  }

  async downloadCurrentPdf(): Promise<void> {
    if (this.currentPdfFile?.fileId && this.originalLeadsheet?.title && this.originalLeadsheet?.id) {
      try {
        const composer = this.originalLeadsheet.composer || 'Unknown';

        await this.fileViewerService.downloadLeadsheet({
          mainFileId: this.currentPdfFile.fileId,
          title: this.originalLeadsheet.title,
          composer: composer,
          id: this.originalLeadsheet.id
        });
      } catch (error) {
        // Fallback to opening in new tab if download fails
        if (this.currentPdfFile.downloadUrl) {
          window.open(this.currentPdfFile.downloadUrl, '_blank');
        } else {
          const downloadUrl = `/api/files/${this.currentPdfFile.fileId}`;
          window.open(downloadUrl, '_blank');
        }
      }
    } else {
      if (this.currentPdfFile?.downloadUrl) {
        window.open(this.currentPdfFile.downloadUrl, '_blank');
      } else if (this.currentPdfFile?.fileId) {
        const downloadUrl = `/api/files/${this.currentPdfFile.fileId}`;
        window.open(downloadUrl, '_blank');
      }
    }
  }

  async downloadLeadsheet(): Promise<void> {
    if (this.originalLeadsheet?.mainFileId && this.originalLeadsheet?.title && this.originalLeadsheet?.id) {
      try {
        const composer = this.originalLeadsheet.composer || 'Unknown';

        await this.fileViewerService.downloadLeadsheet({
          mainFileId: this.originalLeadsheet.mainFileId,
          title: this.originalLeadsheet.title,
          composer: composer,
          id: this.originalLeadsheet.id
        });
      } catch (error) {
        // Fallback to opening in new tab if download fails
        const downloadUrl = `/api/files/${this.originalLeadsheet.mainFileId}`;
        window.open(downloadUrl, '_blank');
      }
    }
  }
}
