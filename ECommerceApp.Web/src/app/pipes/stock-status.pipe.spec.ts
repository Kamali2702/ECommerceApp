import { StockStatusPipe } from './stock-status.pipe';

describe('StockStatusPipe', () => {
  const pipe = new StockStatusPipe();

  it('should return Out of stock when quantity is zero', () => {
    expect(pipe.transform(0)).toBe('Out of stock');
  });

  it('should return Out of stock when quantity is negative', () => {
    expect(pipe.transform(-1)).toBe('Out of stock');
  });

  it('should return Low stock when quantity is between one and five', () => {
    expect(pipe.transform(3)).toBe('Low stock');
  });

  it('should return In stock when quantity is above five', () => {
    expect(pipe.transform(10)).toBe('In stock');
  });
});
