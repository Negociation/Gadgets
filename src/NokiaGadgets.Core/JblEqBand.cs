namespace NokiaGadgets.Core;

public readonly record struct JblEqBand(byte Type, float Frequency, float Gain, float Q);

public readonly record struct JblEqGraphPoint(double X, double Y);
