import { Component, Input, Output, EventEmitter, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-preview-viewer',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './preview-viewer.component.html',
  styleUrls: ['./preview-viewer.component.css']
})
export class PreviewViewerComponent {
  @Input() images: string[] = [];
  @Input() showPageIndicator = true;
  @Input() showThumbnails = false;
  @Input() autoHeight = false;
  @Output() imageChange = new EventEmitter<number>();

  currentIndex = 0;

  get currentImage(): string | undefined {
    return this.images[this.currentIndex];
  }

  get canGoPrevious(): boolean {
    return this.currentIndex > 0;
  }

  get canGoNext(): boolean {
    return this.currentIndex < this.images.length - 1;
  }

  get pageIndicatorText(): string {
    if (this.images.length === 0) return '';
    return `${this.currentIndex + 1} / ${this.images.length}`;
  }

  @HostListener('window:keydown', ['$event'])
  handleKeyboardEvent(event: KeyboardEvent): void {
    if (event.key === 'ArrowLeft') {
      this.previous();
    } else if (event.key === 'ArrowRight') {
      this.next();
    }
  }

  previous(): void {
    if (this.canGoPrevious) {
      this.currentIndex--;
      this.imageChange.emit(this.currentIndex);
    }
  }

  next(): void {
    if (this.canGoNext) {
      this.currentIndex++;
      this.imageChange.emit(this.currentIndex);
    }
  }

  selectImage(index: number): void {
    if (index >= 0 && index < this.images.length) {
      this.currentIndex = index;
      this.imageChange.emit(this.currentIndex);
    }
  }
}
