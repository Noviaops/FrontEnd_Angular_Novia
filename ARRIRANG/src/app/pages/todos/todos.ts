import { Component, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { inject } from '@angular/core';
import { ArmyTodo } from '../../core/models/borahae.models';
import { DemoDataService } from '../../core/services/demo-data.service';
import { NotificationService } from '../../core/services/notification.service';
import { ApiDataService } from '../../core/services/api-data.service';
import { AuthService } from '../../core/services/auth.service';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-todos',
  imports: [ReactiveFormsModule],
  templateUrl: './todos.html',
  styleUrl: './todos.scss',
})
export class Todos implements OnInit {
  readonly demo = inject(DemoDataService);
  readonly notifications = inject(NotificationService);
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiDataService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  readonly loadError = signal('');
  readonly todos = this.apiMode ? signal<ArmyTodo[]>([]) : this.demo.todos;
  readonly filter = signal<'all' | 'open' | 'done'>('all');
  readonly editingId = signal<number | null>(null);
  readonly form;

  constructor(private fb: FormBuilder) {
    this.form = this.fb.nonNullable.group({
      title: ['', [Validators.required, Validators.minLength(3)]],
      category: ['Fan Project', Validators.required],
    });
  }

  ngOnInit(): void {
    if (this.apiMode) this.loadTodos();
  }

  canManage(permission: string): boolean {
    return !this.apiMode || this.auth.hasPermission(permission);
  }

  loadTodos(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.api.getTodos().subscribe({
      next: todos => { this.todos.set(todos); this.loading.set(false); },
      error: error => {
        this.loading.set(false);
        this.loadError.set(`Todos could not be loaded (HTTP ${error.status || 'network error'}).`);
        this.notifications.error(this.loadError());
      },
    });
  }

  get filteredTodos(): ArmyTodo[] {
    if (this.filter() === 'done') return this.todos().filter((todo) => todo.done);
    if (this.filter() === 'open') return this.todos().filter((todo) => !todo.done);
    return this.todos();
  }

  setFilter(filter: 'all' | 'open' | 'done'): void {
    this.filter.set(filter);
  }

  addTodo(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const value = this.form.getRawValue();
    if (this.editingId() != null) {
      const id = this.editingId()!;
      if (this.apiMode) {
        const current = this.todos().find(todo => todo.id === id);
        if (!current) return;
        this.api.updateTodo(id, { ...current, ...value }).subscribe({
          next: updated => {
            this.todos.update(items => items.map(todo => todo.id === id ? updated : todo));
            this.editingId.set(null);
            this.form.reset({ title: '', category: 'Fan Project' });
            this.notifications.success('Todo berhasil diperbarui.');
          },
          error: error => this.notifications.error(`Todo gagal diperbarui (HTTP ${error.status || 'network error'}).`),
        });
        return;
      }
      this.todos.update((items) => items.map((todo) => todo.id === id ? { ...todo, title: value.title, category: value.category } : todo));
      this.editingId.set(null);
      this.form.reset({ title: '', category: 'Fan Project' });
      this.notifications.success('Todo berhasil diperbarui.');
      return;
    }
    if (this.apiMode) {
      this.api.createTodo({ ...value, done: false }).subscribe({
        next: todo => {
          this.todos.update(items => [todo, ...items]);
          this.form.reset({ title: '', category: 'Fan Project' });
          this.notifications.success('Todo berhasil ditambahkan.');
        },
        error: error => this.notifications.error(`Todo gagal ditambahkan (HTTP ${error.status || 'network error'}).`),
      });
      return;
    }
    this.todos.update((items) => [...items, { id: Date.now(), title: value.title, category: value.category, done: false }]);
    this.form.reset({ title: '', category: 'Fan Project' });
    this.notifications.success('Todo berhasil ditambahkan.');
  }

  toggleTodo(id: number): void {
    if (this.apiMode) {
      const current = this.todos().find(todo => todo.id === id);
      if (!current) return;
      this.api.updateTodo(id, { ...current, done: !current.done }).subscribe({
        next: updated => {
          this.todos.update(items => items.map(todo => todo.id === id ? updated : todo));
          this.notifications.success('Status todo berhasil diperbarui.');
        },
        error: error => this.notifications.error(`Status todo gagal diperbarui (HTTP ${error.status || 'network error'}).`),
      });
      return;
    }
    this.todos.update((items) => items.map((todo) => todo.id === id ? { ...todo, done: !todo.done } : todo));
    this.notifications.success('Status todo berhasil diperbarui.');
  }

  editTodo(todo: ArmyTodo): void {
    this.editingId.set(todo.id);
    this.form.reset({ title: todo.title, category: todo.category });
  }

  deleteTodo(id: number): void {
    if (!window.confirm('Hapus kegiatan ini?')) return;
    if (this.apiMode) {
      this.api.deleteTodo(id).subscribe({
        next: () => {
          this.todos.update(items => items.filter(todo => todo.id !== id));
          this.notifications.success('Todo berhasil dihapus.');
        },
        error: error => this.notifications.error(`Todo gagal dihapus (HTTP ${error.status || 'network error'}).`),
      });
      return;
    }
    this.todos.update((items) => items.filter((todo) => todo.id !== id));
    this.notifications.success('Todo berhasil dihapus.');
  }
}
