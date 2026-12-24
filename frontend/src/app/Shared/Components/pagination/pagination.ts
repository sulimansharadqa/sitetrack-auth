import { Component, input, output } from '@angular/core';

@Component({
  imports: [],
  selector: 'app-pagination',
  styleUrl: './pagination.css',
  templateUrl: './pagination.html',
})
export class Pagination {
  readonly currentPage = input(1);
  readonly totalPages = input(0);
  readonly disabled = input(false);
  readonly pageChange = output<number>();

  nextPage() {
    if (!this.disabled() && this.currentPage() < this.totalPages()) {
      this.pageChange.emit(this.currentPage() + 1);
    }
  }

  previousPage() {
    if (!this.disabled() && this.currentPage() > 1) {
      this.pageChange.emit(this.currentPage() - 1);
    }
  }
}