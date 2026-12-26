import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PhotoPicker } from './photo-picker';

describe('PhotoPicker', () => {
  let component: PhotoPicker;
  let fixture: ComponentFixture<PhotoPicker>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PhotoPicker],
    }).compileComponents();

    fixture = TestBed.createComponent(PhotoPicker);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
