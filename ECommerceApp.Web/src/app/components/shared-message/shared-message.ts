import { Component, input } from '@angular/core';

@Component({
  selector: 'app-shared-message',
  standalone: true,
  templateUrl: './shared-message.html',
  styleUrl: './shared-message.css'
})
export class SharedMessageComponent {
  readonly message = input('');
  readonly type = input<'success' | 'error'>('success');
}
