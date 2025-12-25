import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable, map } from 'rxjs';
import { LeadsheetService } from '../../core/services/leadsheet.service';
import { OrderService } from '../../core/services/order.service';
import { LeadSheetDto } from '../../core/models/leadsheet.models';
import { CartItem } from '../../core/models/order.models';
import { PreviewViewerComponent } from '../../shared/components/preview-viewer/preview-viewer.component';

@Component({
  selector: 'app-leadsheet-product-detail',
  standalone: true,
  imports: [CommonModule, PreviewViewerComponent],
  templateUrl: './leadsheet-product-detail.component.html',
  styleUrls: ['./leadsheet-product-detail.component.css']
})
export class LeadsheetProductDetailComponent implements OnInit {
  leadsheet$!: Observable<LeadSheetDto>;
  previewImages: string[] = [];

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private leadsheetService: LeadsheetService,
    private orderService: OrderService
  ) {}

  ngOnInit(): void {
    this.route.paramMap.subscribe(params => {
      const id = params.get('id');
      if (id) {
        this.loadLeadSheet(id);
      }
    });
  }

  private loadLeadSheet(id: string): void {
    this.leadsheet$ = this.leadsheetService.getLeadsheet(id).pipe(
      map(leadsheet => {
        // Convert pdfPreviewUrls dictionary to sorted array of URLs
        if (leadsheet.pdfPreviewUrls) {
          this.previewImages = Object.entries(leadsheet.pdfPreviewUrls)
            .map(([key, url]) => ({ key, url }))
            .sort((a, b) => {
              // Extract page numbers from keys like "page-1", "page-2"
              const pageA = parseInt(a.key.split('-')[1] || '0', 10);
              const pageB = parseInt(b.key.split('-')[1] || '0', 10);
              return pageA - pageB;
            })
            .map(page => page.url);
        }
        return leadsheet;
      })
    );
  }

  formatPrice(price: number | undefined, currency: string | undefined): string {
    if (price === undefined || price === null) {
      return 'Free';
    }
    const currencySymbol = currency === 'USD' ? '$' : currency || '$';
    return `${currencySymbol}${price.toFixed(2)}`;
  }

  getDefaultThumbnail(): string {
    return 'assets/images/default-leadsheet.png';
  }

  goBack(): void {
    this.router.navigate(['/']);
  }

  addToCart(leadsheet: LeadSheetDto): void {
    const cartItem: CartItem = {
      leadsheetId: leadsheet.id,
      title: leadsheet.title,
      composer: leadsheet.composerName || leadsheet.composer || 'Unknown',
      price: leadsheet.price,
      currency: leadsheet.currency,
      licenseType: leadsheet.licenseType,
      thumbnailUrl: leadsheet.thumbnailUrl
    };

    this.orderService.addToCart(cartItem);
    this.router.navigate(['/cart']);
  }
}
