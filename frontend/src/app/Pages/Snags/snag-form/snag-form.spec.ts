import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SnagForm } from './snag-form';

describe('SnagForm', () => {
  let component: SnagForm;
  let fixture: ComponentFixture<SnagForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SnagForm],
    }).compileComponents();

    fixture = TestBed.createComponent(SnagForm);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('projectId', '1');
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
