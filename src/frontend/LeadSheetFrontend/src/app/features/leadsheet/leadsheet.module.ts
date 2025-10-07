import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';

import { LeadsheetRoutingModule } from './leadsheet-routing.module';
import { LeadsheetWorkspaceComponent } from './components/leadsheet-workspace/leadsheet-workspace.component';
import { LeadsheetListComponent } from './components/leadsheet-list/leadsheet-list.component';
import { LeadsheetListTableComponent } from './components/leadsheet-list-table/leadsheet-list-table.component';
import { LeadsheetCreateComponent } from './components/leadsheet-create/leadsheet-create.component';
import { LeadsheetEditComponent } from './components/leadsheet-edit/leadsheet-edit.component';
import { LeadsheetDetailComponent } from './components/leadsheet-detail/leadsheet-detail.component';

@NgModule({
  imports: [
    CommonModule,
    LeadsheetRoutingModule,
    // Import standalone components
    LeadsheetWorkspaceComponent,
    LeadsheetListComponent,
    LeadsheetListTableComponent,
    LeadsheetCreateComponent,
    LeadsheetEditComponent,
    LeadsheetDetailComponent
  ]
})
export class LeadsheetModule { }
