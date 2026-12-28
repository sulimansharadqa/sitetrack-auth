import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { errorMessage } from '../../../Core/Services/api-error';
import { DashboardService } from '../../../Core/Services/dashboard-service';
import { DashboardCharts, DashboardKpis } from '../../../Models/dashboard';

@Component({
  imports: [RouterLink, BaseChartDirective],
  selector: 'app-dashboard',
  styleUrl: './dashboard.css',
  templateUrl: './dashboard.html',
})
export class Dashboard implements OnInit {
  private dashboardService = inject(DashboardService);

  kpis = signal<DashboardKpis | null>(null);
  charts = signal<DashboardCharts | null>(null);
  kpiError = signal('');
  chartError = signal('');

  velocity = computed<ChartConfiguration<'bar'>['data']>(() => {
    const points = this.charts()?.weeklyTaskVelocity ?? [];
    return {
      labels: points.map((p) => p.weekLabel),
      datasets: [{ label: 'Tasks completed', data: points.map((p) => p.completedCount), backgroundColor: '#13294B' }],
    };
  });

  severity = computed<ChartConfiguration<'bar'>['data']>(() => {
    const rows = this.charts()?.openSnagsBySeverity ?? [];
    return {
      labels: rows.map((r) => r.projectName),
      datasets: [
        { label: 'Minor', data: rows.map((r) => r.minor), backgroundColor: '#6b7a90' },
        { label: 'Major', data: rows.map((r) => r.major), backgroundColor: '#f2a900' },
        { label: 'Critical', data: rows.map((r) => r.critical), backgroundColor: '#a61b1b' },
      ],
    };
  });

  velocityOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    scales: { y: { beginAtZero: true, ticks: { precision: 0 } } },
  };
  severityOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    scales: { x: { stacked: true }, y: { stacked: true, beginAtZero: true, ticks: { precision: 0 } } },
  };

  // Two separate requests: a chart error never hides the numbers.
  ngOnInit(): void {
    this.dashboardService.getKpis().subscribe({
      next: (kpis) => this.kpis.set(kpis),
      error: (error) => this.kpiError.set(errorMessage(error)),
    });
    this.dashboardService.getCharts().subscribe({
      next: (charts) => this.charts.set(charts),
      error: (error) => this.chartError.set(errorMessage(error, 'Charts could not be loaded.')),
    });
  }
}
