import { TestBed } from '@angular/core/testing';
import { SharedMessageComponent } from './shared-message';

describe('SharedMessageComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SharedMessageComponent]
    }).compileComponents();
  });

  it('should display a success message', () => {
    const fixture = TestBed.createComponent(SharedMessageComponent);

    fixture.componentRef.setInput('message', 'Saved successfully.');
    fixture.componentRef.setInput('type', 'success');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Saved successfully.');
    expect(fixture.nativeElement.querySelector('.success')).toBeTruthy();
  });

  it('should display an error message with alert role', () => {
    const fixture = TestBed.createComponent(SharedMessageComponent);

    fixture.componentRef.setInput('message', 'Something went wrong.');
    fixture.componentRef.setInput('type', 'error');
    fixture.detectChanges();

    const element = fixture.nativeElement.querySelector('.error');

    expect(element).toBeTruthy();
    expect(element.textContent).toContain('Something went wrong.');
    expect(element.getAttribute('role')).toBe('alert');
  });

  it('should not display an empty message', () => {
    const fixture = TestBed.createComponent(SharedMessageComponent);

    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.message')).toBeNull();
  });
});
