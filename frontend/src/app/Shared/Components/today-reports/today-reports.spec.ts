import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TodayReports } from './today-reports';

describe('TodayReports', () => {
  let component: TodayReports;
  let fixture: ComponentFixture<TodayReports>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TodayReports],
    }).compileComponents();

    fixture = TestBed.createComponent(TodayReports);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
