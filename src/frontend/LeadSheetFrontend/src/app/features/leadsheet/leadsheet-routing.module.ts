import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { LeadsheetWorkspaceComponent } from './components/leadsheet-workspace/leadsheet-workspace.component';
import { LeadsheetListComponent } from './components/leadsheet-list/leadsheet-list.component';
import { LeadsheetListTableComponent } from './components/leadsheet-list-table/leadsheet-list-table.component';
import { LeadsheetCreateComponent } from './components/leadsheet-create/leadsheet-create.component';
import { LeadsheetEditComponent } from './components/leadsheet-edit/leadsheet-edit.component';
import { LeadsheetDetailComponent } from './components/leadsheet-detail/leadsheet-detail.component';

const routes: Routes = [
  {
    path: '',
    component: LeadsheetWorkspaceComponent,
    children: [
      { path: '', component: LeadsheetListComponent },
      { path: 'list-table', component: LeadsheetListTableComponent },
      { path: 'create', component: LeadsheetCreateComponent },
      { path: 'edit/:id', component: LeadsheetEditComponent },
      { path: 'list', redirectTo: '', pathMatch: 'full' },
      { path: ':id', component: LeadsheetDetailComponent } // Add route for individual leadsheet viewing
    ]
  }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class LeadsheetRoutingModule {}
