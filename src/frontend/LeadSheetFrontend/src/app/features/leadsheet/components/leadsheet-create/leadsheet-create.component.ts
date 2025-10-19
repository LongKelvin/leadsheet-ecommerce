import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators, FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Subject, takeUntil, BehaviorSubject, Observable, map } from 'rxjs';

import { LeadsheetService } from '../../../../core/services/leadsheet.service';
import { LeadsheetUploadService } from '../../../../core/services/file-upload.service';
import { FileViewerService } from '../../../../core/services/file-viewer.service';
import { NotificationService } from '../../../../core/services/notification.service';
import { DifficultyLevelService, DifficultyLevel } from '../../../../core/services/difficulty-level.service';
import { CurrencyService } from '../../../../core/services/currency.service';
import { CreateDraftLeadSheetRequest } from '../../../../core/models/leadsheet.models';
import { Genre } from '../../../../core/enums/leadsheet.enums';
import { PricingData } from '../../../../core/models/currency.models';
import { PricingInputComponent } from '../../../../shared/components/pricing-input/pricing-input.component';

// Import generated API clients
import { GenresApiClient, MusicalKeysApiClient, MusiciansApiClient } from '../../../../api/reference-data-client';
import { GenreDto, MusicalKeyDto, MusicianDto, CreateMusicianCommand } from '../../../../api/reference-data-client';


type StepType = 'form' | 'upload' | 'complete';

interface SubmissionState {
  currentStep: StepType;
  progress: number;
  error?: string;
}

interface UploadedFiles {
  pdf?: File;
  audio?: File;
}

interface UploadProgress {
  pdf: number | null;
  audio: number | null;
}

interface UploadErrors {
  pdf?: string;
  audio?: string;
}

@Component({
  selector: 'app-leadsheet-create',
  standalone: true,
  templateUrl: './leadsheet-create.component.html',
  styleUrls: ['./leadsheet-create.component.css'],
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    PricingInputComponent
  ]
})
export class LeadsheetCreateComponent implements OnInit, OnDestroy {
  private destroy$ = new Subject<void>();
  private submissionStateSubject = new BehaviorSubject<SubmissionState>({
    currentStep: 'form',
    progress: 0
  });


  submissionState$ = this.submissionStateSubject.asObservable();


  leadsheetForm: FormGroup;
  
  // Pricing management for VND/USD currency selection and discount support
  currentPricing?: PricingData;
  isPricingValid: boolean = false;

  uploadedFiles: UploadedFiles = {};
  uploadProgress: UploadProgress = { pdf: null, audio: null };
  uploadErrors: UploadErrors = {};
  isDragOver = false;
  isCreating = false;
  isUploading = false;
  

  createdLeadsheet?: any;


  genres$: Observable<GenreDto[]>;
  musicalKeys$: Observable<MusicalKeyDto[]>;
  composers$: Observable<MusicianDto[]>;
  arrangers$: Observable<MusicianDto[]>;
  
  // Search functionality
  composerSearchTerm = '';
  arrangerSearchTerm = '';
  filteredComposers$?: Observable<MusicianDto[]>;
  filteredArrangers$?: Observable<MusicianDto[]>;
  

  showCreateMusicianModal = false;
  createMusicianType: 'composer' | 'arranger' = 'composer';
  isCreatingMusician = false;
  

  musicianName = '';
  musicianBio = '';
  musicianNationality = '';
  

  createMusicianForm: any = { valid: true };


  difficultyLevels: DifficultyLevel[] = [];

  constructor(
    private fb: FormBuilder,
    private router: Router,
    private leadsheetService: LeadsheetService,
    private uploadService: LeadsheetUploadService,
    private fileViewerService: FileViewerService,
    private notificationService: NotificationService,
    private genresApi: GenresApiClient,
    private musicalKeysApi: MusicalKeysApiClient,
    private musiciansApi: MusiciansApiClient,
    private difficultyLevelService: DifficultyLevelService,
    public currencyService: CurrencyService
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

  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private createForm(): FormGroup {
    return this.fb.group({
      title: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(255)]],
      composer: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(255)]],
      composerId: ['', [Validators.required]],
      arranger: [''], // Optional arranger display name
      arrangerId: [''], // Optional arranger ID
      genreId: ['', [Validators.required]], // Changed to genreId for API
      musicalKeyId: ['', [Validators.required]], // Changed to musicalKeyId for API
      difficulty: ['', [Validators.required]],
      tempo: [null, [Validators.min(40), Validators.max(300)]],
      // Note: price removed - now handled by PricingInputComponent
      description: ['', [Validators.maxLength(1000)]]
    });
  }

  // Form validation helpers
  isFieldInvalid(fieldName: string): boolean {
    const field = this.leadsheetForm.get(fieldName);
    return !!(field && field.invalid && (field.dirty || field.touched));
  }

  // Pricing change handlers for VND/USD currency selection
  onPricingChange(pricingData: PricingData): void {
    this.currentPricing = pricingData;
    console.log('LeadsheetCreate - Pricing updated:', {
      currency: pricingData.currency,
      currencyId: pricingData.currencyId,
      price: pricingData.price,
      licenseType: pricingData.licenseType
    });
  }

  onPricingValidityChange(isValid: boolean): void {
    this.isPricingValid = isValid;
  }

  // Check if the entire form (including pricing) is valid
  isFormValidForSubmission(): boolean {
    return this.leadsheetForm.valid && this.isPricingValid && !!this.currentPricing;
  }

  // Step management
  getStepClasses(step: string): string {
    const currentState = this.submissionStateSubject.value;
    const stepOrder = ['form', 'upload', 'complete'];
    const currentIndex = stepOrder.indexOf(currentState.currentStep);
    const stepIndex = stepOrder.indexOf(step);
    
    if (stepIndex < currentIndex) {
      return 'completed';
    } else if (stepIndex === currentIndex) {
      return 'active';
    } else {
      return 'inactive';
    }
  }

  // Form submission
  async onSubmit(): Promise<void> {
    if (!this.isFormValidForSubmission() || this.isCreating) {
      this.leadsheetForm.markAllAsTouched();
      return;
    }

    if (!this.currentPricing) {
      console.error('No pricing data available');
      return;
    }

    this.isCreating = true;
    
    try {
      const formValue = this.leadsheetForm.value;
      
      // Calculate final price with discount if applicable
      const finalPrice = this.currentPricing.finalPrice || this.currentPricing.price;
      
      const createRequest: CreateDraftLeadSheetRequest = {
        title: formValue.title,
        composerId: formValue.composerId, // Required musician ID
        genreId: formValue.genreId, // Use genreId instead of genre string
        musicalKeyId: formValue.musicalKeyId, // Use musicalKeyId instead of keySignature string
        difficulty: formValue.difficulty,
        tempo: formValue.tempo,
        // Use final price from PricingInputComponent (includes discount calculation)
        price: finalPrice,
        description: formValue.description || undefined,
        arrangerId: formValue.arrangerId || undefined, // Optional musician ID
        timeSignature: '4/4',
        currency: this.currentPricing.currency,
        licenseType: this.currentPricing.licenseType
      };

      console.log('Creating leadsheet with VND/USD pricing:', {
        currency: this.currentPricing.currency,
        currencyId: this.currentPricing.currencyId,
        originalPrice: this.currentPricing.price,
        discount: this.currentPricing.discountPercentage,
        finalPrice: finalPrice,
        licenseType: this.currentPricing.licenseType
      });

      console.log('Final API request being sent:', createRequest);

      this.createdLeadsheet = await this.leadsheetService.createDraft(createRequest).toPromise();
      
      // Move to upload step
      this.submissionStateSubject.next({
        currentStep: 'upload',
        progress: 33
      });

    } catch (error) {
      console.error('Error creating leadsheet:', error);
      this.submissionStateSubject.next({
        currentStep: 'form',
        progress: 0,
        error: 'Failed to create leadsheet. Please try again.'
      });
    } finally {
      this.isCreating = false;
    }
  }

  // File handling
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

  onFileSelected(event: Event, fileType: 'pdf' | 'audio'): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      this.handleFileSelection(input.files[0], fileType);
    }
  }

  private handleFileSelection(file: File, fileType: 'pdf' | 'audio'): void {
    // Clear previous errors
    delete this.uploadErrors[fileType];

    // Validate file
    const validation = this.validateFile(file, fileType);
    if (!validation.isValid) {
      this.uploadErrors[fileType] = validation.error;
      return;
    }

    // Store file
    this.uploadedFiles[fileType] = file;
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
      if (!file.type.includes('audio')) {
        return { isValid: false, error: 'Please select an audio file.' };
      }
      if (file.size > 50 * 1024 * 1024) { // 50MB
        return { isValid: false, error: 'Audio file must be smaller than 50MB.' };
      }
    }

    return { isValid: true };
  }

  removeFile(fileType: 'pdf' | 'audio'): void {
    delete this.uploadedFiles[fileType];
    delete this.uploadErrors[fileType];
    this.uploadProgress[fileType] = null;
  }

  // File upload
  async uploadFiles(): Promise<void> {
    if (!this.uploadedFiles.pdf || !this.createdLeadsheet || this.isUploading) {
      return;
    }

    this.isUploading = true;

    try {
      // Upload PDF file
      if (this.uploadedFiles.pdf) {
        await this.uploadFile(this.uploadedFiles.pdf, 'pdf', 'main');
      }

      // Upload audio file if present
      if (this.uploadedFiles.audio) {
        await this.uploadFile(this.uploadedFiles.audio, 'audio', 'audio');
      }

      // Refresh leadsheet data to get file IDs
      await this.refreshLeadsheetData();

      // Move to complete step
      this.submissionStateSubject.next({
        currentStep: 'complete',
        progress: 100
      });

    } catch (error) {
      console.error('Error uploading files:', error);
      this.submissionStateSubject.next({
        currentStep: 'upload',
        progress: 33,
        error: 'Failed to upload files. Please try again.'
      });
    } finally {
      this.isUploading = false;
    }
  }

  private async uploadFile(file: File, fileType: 'pdf' | 'audio', purpose: 'main' | 'audio'): Promise<void> {
    if (!this.createdLeadsheet) {
      throw new Error('No leadsheet created');
    }

    // Reset progress
    this.uploadProgress[fileType] = 0;

    try {
      await this.uploadService.uploadLeadsheetFile(this.createdLeadsheet.id, file, purpose);

      // Complete progress
      this.uploadProgress[fileType] = 100;

    } catch (error) {
      this.uploadErrors[fileType] = `Failed to upload ${fileType} file`;
      throw error;
    }
  }

  /**
   * Refresh leadsheet data after upload to get file IDs
   */
  private async refreshLeadsheetData(): Promise<void> {
    if (!this.createdLeadsheet?.id) {
      console.log('No leadsheet ID available for refresh');
      return;
    }

    console.log('Refreshing leadsheet data for ID:', this.createdLeadsheet.id);

    try {
      const updatedLeadsheet = await this.leadsheetService.getLeadsheet(this.createdLeadsheet.id).toPromise();
      
      console.log('Retrieved updated leadsheet:', {
        id: updatedLeadsheet?.id,
        mainFileId: updatedLeadsheet?.mainFileId,
        audioPreviewFileId: updatedLeadsheet?.audioPreviewFileId,
        hasConfirmedFiles: updatedLeadsheet?.hasConfirmedFiles,
        status: updatedLeadsheet?.status
      });
      
      if (updatedLeadsheet) {
        // Update the created leadsheet with the latest data including file IDs
        this.createdLeadsheet = {
          ...this.createdLeadsheet,
          mainFileId: updatedLeadsheet.mainFileId,
          audioPreviewFileId: updatedLeadsheet.audioPreviewFileId,
          hasConfirmedFiles: updatedLeadsheet.hasConfirmedFiles,
          status: updatedLeadsheet.status
        };
        
        console.log('Updated createdLeadsheet with:', {
          mainFileId: this.createdLeadsheet.mainFileId,
          hasConfirmedFiles: this.createdLeadsheet.hasConfirmedFiles,
          status: this.createdLeadsheet.status
        });
      } else {
        console.log('No updated leadsheet data received');
      }
    } catch (error) {
      console.error('Error refreshing leadsheet data:', error);
      // Don't throw error here as the upload was successful
    }
  }

  // Navigation
  goBackToForm(): void {
    this.submissionStateSubject.next({
      currentStep: 'form',
      progress: 0
    });
  }

  cancel(): void {
    this.router.navigate(['/leadsheets']);
  }

  createAnother(): void {
    // Reset component state
    this.leadsheetForm.reset();
    this.uploadedFiles = {};
    this.uploadProgress = { pdf: null, audio: null };
    this.uploadErrors = {};
    this.createdLeadsheet = undefined;
    
    this.submissionStateSubject.next({
      currentStep: 'form',
      progress: 0
    });
  }

  async viewLeadsheet(): Promise<void> {
    if (!this.createdLeadsheet?.id) {
      this.notificationService.showError('No leadsheet available to view');
      return;
    }

    console.log('viewLeadsheet called with:', {
      leadsheetId: this.createdLeadsheet.id,
      mainFileId: this.createdLeadsheet.mainFileId,
      hasConfirmedFiles: this.createdLeadsheet.hasConfirmedFiles,
      status: this.createdLeadsheet.status
    });

    try {
      // Always refresh data first to ensure we have latest file info
      await this.refreshLeadsheetData();
      
      console.log('After refresh:', {
        mainFileId: this.createdLeadsheet.mainFileId,
        hasConfirmedFiles: this.createdLeadsheet.hasConfirmedFiles,
        status: this.createdLeadsheet.status
      });
      
      // Check if we have a main PDF file to view
      if (this.createdLeadsheet.mainFileId) {
        console.log('Attempting to view PDF file:', this.createdLeadsheet.mainFileId);
        await this.viewMainFile();
      } else {
        console.log('No mainFileId found, navigating to detail page instead');
        // If no main file, navigate to the leadsheet detail page
        this.router.navigate(['/leadsheets', this.createdLeadsheet.id]);
      }
    } catch (error) {
      console.error('Error viewing leadsheet:', error);
      this.notificationService.showError('Failed to open leadsheet viewer. Navigating to detail page instead.');
      
      // Fallback to navigation
      this.router.navigate(['/leadsheets', this.createdLeadsheet.id]);
    }
  }

  /**
   * View the main PDF file in a new window
   */
  private async viewMainFile(): Promise<void> {
    if (!this.createdLeadsheet?.mainFileId) {
      throw new Error('No main file available');
    }

    console.log('Opening PDF viewer for file:', this.createdLeadsheet.mainFileId);

    try {
      const fileName = `${this.createdLeadsheet.title} - ${this.createdLeadsheet.composer}.pdf`;
      
      const newWindow = await this.fileViewerService.viewPdf(
        this.createdLeadsheet.mainFileId,
        fileName,
        {
          windowName: `leadsheet_${this.createdLeadsheet.id}`,
          fallbackToDownload: true
        }
      );
      
      if (newWindow) {
        console.log('PDF viewer window opened successfully');
        this.notificationService.showSuccess('Opening PDF viewer in a new window');
      } else {
        console.log('PDF viewer window was blocked or failed to open, but download might have started');
        this.notificationService.showSuccess('PDF download started (popup may have been blocked)');
      }
    } catch (error) {
      console.error('Error opening PDF viewer:', error);
      throw error;
    }
  }

  /**
   * Download the main PDF file
   */
  async downloadLeadsheet(): Promise<void> {
    if (!this.createdLeadsheet?.mainFileId) {
      this.notificationService.showError('No main file available for download');
      return;
    }

    try {
      const fileName = `${this.createdLeadsheet.title} - ${this.createdLeadsheet.composer}.pdf`;
      
      await this.fileViewerService.downloadFile(
        this.createdLeadsheet.mainFileId,
        fileName
      );
      
      this.notificationService.showSuccess('Download started');
    } catch (error) {
      console.error('Error downloading file:', error);
      this.notificationService.showError('Failed to download file. Please try again.');
    }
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
    // Update the form value as user types
    this.leadsheetForm.patchValue({ composer: searchTerm });
    this.filteredComposers$ = this.composers$.pipe(
      map(musicians => this.filterMusicians(musicians, searchTerm))
    );
  }

  onArrangerSearch(searchTerm: string): void {
    this.arrangerSearchTerm = searchTerm;
    // Update the form value as user types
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

  onComposerSelect(composer: MusicianDto): void {
    this.leadsheetForm.patchValue({ 
      composer: composer.name,
      composerId: composer.id 
    });
    this.composerSearchTerm = composer.name || '';
    // Clear the filtered list to hide dropdown
    this.filteredComposers$ = this.composers$.pipe(map(() => []));
  }

  onArrangerSelect(arranger: MusicianDto): void {
    this.leadsheetForm.patchValue({ 
      arranger: arranger.name,
      arrangerId: arranger.id 
    });
    this.arrangerSearchTerm = arranger.name || '';
    // Clear the filtered list to hide dropdown
    this.filteredArrangers$ = this.arrangers$.pipe(map(() => []));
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
      // Create the command object properly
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
        // Update the form with the new musician
        if (this.createMusicianType === 'composer') {
          this.leadsheetForm.patchValue({ composer: newMusician.name });
          this.composerSearchTerm = newMusician.name;
        } else {
          this.leadsheetForm.patchValue({ arranger: newMusician.name });
          this.arrangerSearchTerm = newMusician.name;
        }
        
        // Refresh the musicians list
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

  // Utility methods
  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }
}