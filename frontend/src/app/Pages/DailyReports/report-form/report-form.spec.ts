import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ReportForm } from './report-form';

describe('ReportForm', () => {
  let component: ReportForm;
  let fixture: ComponentFixture<ReportForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ReportForm],
    }).compileComponents();

    fixture = TestBed.createComponent(ReportForm);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('projectId', '1');
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});