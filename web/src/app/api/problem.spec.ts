import { HttpErrorResponse } from '@angular/common/http';
import { problemMessage } from './problem';

describe('problemMessage', () => {
  it('uses the detail the API sends in a ProblemDetails body', () => {
    const err = new HttpErrorResponse({
      status: 404,
      error: { detail: 'No forecast has been stored yet.' },
    });

    expect(problemMessage(err)).toBe('No forecast has been stored yet.');
  });

  it('explains a network failure in plain words', () => {
    const err = new HttpErrorResponse({ status: 0 });

    expect(problemMessage(err)).toContain('Cannot reach the server');
  });

  it('falls back to a generic message for anything else', () => {
    const err = new HttpErrorResponse({ status: 500, error: 'boom' });

    expect(problemMessage(err)).toContain('Something went wrong');
  });

  it('copes with a thrown value that is not an HTTP error', () => {
    expect(problemMessage(new Error('x'))).toContain('Something went wrong');
  });
});
