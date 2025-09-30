import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';

interface CreateLeadSheetRequest {
  title: string;
  composer: string;
  arranger?: string;
  genre: string;
  keySignature: string;
  tempo?: number;
  timeSignature?: string;
  difficulty: string;
  description?: string;
  price: number;
}

@Component({
  selector: 'app-leadsheet-create',
  standalone: true,
  templateUrl: './leadsheet-create.component.html',
  styleUrls: ['./leadsheet-create.component.css'],
  imports: [CommonModule, RouterModule, ReactiveFormsModule]
})
export class LeadsheetCreateComponent implements OnInit {
  createForm: FormGroup;
  isSubmitting = false;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  // Form options
  genres = [
    'Jazz Standard',
    'Blues',
    'Pop',
    'Rock',
    'Classical',
    'Folk',
    'R&B',
    'Country',
    'Latin',
    'Other'
  ];

  difficulties = [
    'Beginner',
    'Intermediate',
    'Advanced',
    'Expert'
  ];

  keySignatures = [
    'C Major', 'G Major', 'D Major', 'A Major', 'E Major', 'B Major', 'F# Major',
    'C# Major', 'F Major', 'Bb Major', 'Eb Major', 'Ab Major', 'Db Major',
    'Gb Major', 'A Minor', 'E Minor', 'B Minor', 'F# Minor', 'C# Minor',
    'G# Minor', 'D# Minor', 'A# Minor', 'D Minor', 'G Minor', 'C Minor',
    'F Minor', 'Bb Minor', 'Eb Minor'
  ];

  timeSignatures = [
    '4/4', '3/4', '2/4', '6/8', '9/8', '12/8', '5/4', '7/8', '2/2'
  ];

  constructor(
    private fb: FormBuilder,
    private router: Router
  ) {
    this.createForm = this.fb.group({
      title: ['', [Validators.required, Validators.maxLength(100)]],
      composer: ['', [Validators.required, Validators.maxLength(100)]],
      arranger: ['', Validators.maxLength(100)],
      genre: ['', Validators.required],
      keySignature: ['', Validators.required],
      tempo: [null, [Validators.min(40), Validators.max(300)]],
      timeSignature: ['4/4'],
      difficulty: ['', Validators.required],
      description: ['', Validators.maxLength(500)],
      price: [0, [Validators.required, Validators.min(0), Validators.max(999.99)]]
    });
  }

  ngOnInit(): void {
    // Component initialization
  }

  onSubmit(): void {
    if (this.createForm.invalid) {
      this.markFormGroupTouched();
      this.errorMessage = 'Please fill out all required fields correctly.';
      return;
    }

    this.isSubmitting = true;
    this.errorMessage = null;
    this.successMessage = null;

    const formData = this.createForm.value as CreateLeadSheetRequest;
    
    // Mock API call - replace with actual service call
    console.log('Creating leadsheet with data:', formData);
    
    setTimeout(() => {
      try {
        // Simulate successful creation
        this.successMessage = 'LeadSheet draft created successfully! Redirecting to edit page...';
        
        setTimeout(() => {
          // Simulate navigation to edit page
          this.router.navigate(['/leadsheets'], { 
            queryParams: { created: 'true', title: formData.title } 
          });
        }, 2000);
        
      } catch (error) {
        this.errorMessage = 'Failed to create leadsheet. Please try again.';
      } finally {
        this.isSubmitting = false;
      }
    }, 1500);
  }

  onCancel(): void {
    this.router.navigate(['/leadsheets']);
  }

  private markFormGroupTouched(): void {
    Object.keys(this.createForm.controls).forEach(key => {
      const control = this.createForm.get(key);
      control?.markAsTouched();
    });
  }

  // Utility methods for form validation display
  isFieldInvalid(fieldName: string): boolean {
    const field = this.createForm.get(fieldName);
    return !!(field?.invalid && field?.touched);
  }

  getFieldError(fieldName: string): string {
    const field = this.createForm.get(fieldName);
    if (field?.errors && field?.touched) {
      if (field.errors['required']) return `${this.getFieldLabel(fieldName)} is required`;
      if (field.errors['maxlength']) return `${this.getFieldLabel(fieldName)} is too long`;
      if (field.errors['min']) return `${this.getFieldLabel(fieldName)} must be at least ${field.errors['min'].min}`;
      if (field.errors['max']) return `${this.getFieldLabel(fieldName)} must be at most ${field.errors['max'].max}`;
    }
    return '';
  }

  private getFieldLabel(fieldName: string): string {
    const labels: { [key: string]: string } = {
      title: 'Title',
      composer: 'Composer',
      arranger: 'Arranger',
      genre: 'Genre',
      keySignature: 'Key Signature',
      tempo: 'Tempo',
      timeSignature: 'Time Signature',
      difficulty: 'Difficulty',
      description: 'Description',
      price: 'Price'
    };
    return labels[fieldName] || fieldName;
  }
}