using System;

public class OrganPipe
{
    private int _midiNumber;
    private double _widthFraction;
    private double _semitoneDeviation;
    private double _halvingSpeed;
    private bool _isOpen;
    private double _isingNumber;
    private double _windPressure;
    private bool _isCylindrical;

    public double Frequency { get; private set; }
    public double PipeLength { get; private set; }
    public double WidthRectangular { get; private set; }
    public double DepthRectangular { get; private set; }
    public double MouthHeight { get; private set; }
    public double PipeDiameter { get; private set; }
    public double Circumference { get; private set; }
    public double MouthWidth { get; private set; }
    public double Windsheet { get; private set; }
    public double Airflow { get; private set; }

    public int MidiNumber
    {
        get => _midiNumber;
        set { _midiNumber = value; CalculateOrganPipeDimensions(); }
    }

    public OrganPipe(int midiNumber, double widthFraction, double semitoneDeviation,
                     double halvingSpeed, bool isOpen, double isingNumber,
                     double windPressure, bool isCylindrical = false)
    {
        _midiNumber       = midiNumber;
        _widthFraction    = widthFraction;
        _semitoneDeviation = semitoneDeviation;
        _halvingSpeed     = halvingSpeed;
        _isOpen           = isOpen;
        _isingNumber      = isingNumber;
        _windPressure     = windPressure;
        _isCylindrical    = isCylindrical;

        // Niet automatisch berekenen in constructor zodat
        // de form altijd expliciet CalculateDimensions() aanroept.
    }

    // FIX: publieke alias zodat organpipeform.cs kan aanroepen als pipe.CalculateDimensions()
    public void CalculateDimensions() => CalculateOrganPipeDimensions();

    public void CalculateOrganPipeDimensions()
    {
        Frequency     = 440.0 * Math.Pow(2, (_midiNumber - 69) / 12.0);
        PipeLength    = CalculateOrganPipeLength(Frequency);
        PipeDiameter  = CalculatePipeDiameter();
        Circumference = Math.PI * PipeDiameter;

        var rect = CalculateRectangularPipeDimensions(PipeDiameter);
        WidthRectangular = rect.width;
        DepthRectangular = rect.depth;

        MouthHeight = CalculateMouthHeight(Frequency);
        MouthWidth  = Circumference * _widthFraction;
        Windsheet   = CalculateWindsheet(_isingNumber, _windPressure);
        Airflow     = CalculateAirflow();
    }

    private double CalculateAirflow()
        => 20.45 * MouthWidth * Windsheet * Math.Sqrt(_windPressure / 25.4);

    private double CalculatePipeDiameter()
        => 155.5 / Math.Pow(2, (_midiNumber + _semitoneDeviation - 36) / (_halvingSpeed - 1));

    private (double width, double depth) CalculateRectangularPipeDimensions(double cylinderDiameter)
    {
        double area    = Math.PI * Math.Pow(cylinderDiameter / 2, 2);
        double widthR  = Circumference * _widthFraction;
        double depthR  = area / widthR;
        return (widthR, depthR);
    }

    private double CalculateOrganPipeLength(double frequency)
    {
        double c = 343.0 * 1000; // mm/s
        return _isOpen ? c / (2 * frequency) : c / (4 * frequency);
    }

    private double CalculateMouthHeight(double frequency)
    {
        return _isOpen
            ? 550 / Math.Pow(2, Math.Log(frequency))
            : Math.Pow(3.018 - 0.233 * Math.Log(frequency), 5);
    }

    private double CalculateWindsheet(double isingNumber, double airPressure)
        => (2.409e-9 * (Math.Pow(isingNumber, 2) * Math.Pow(Frequency, 2) * Math.Pow(MouthHeight, 3))) / (airPressure / 25.4);

    public void PrintOrganPipeDimensions()
    {
        string openOrClosed = _isOpen ? "Open" : "Closed";
        AppLogger.Log($"Organ Pipe Dimensions for MIDI {_midiNumber} ({openOrClosed}):");
        AppLogger.Log($"Frequency: {Frequency:F2} Hz");
        AppLogger.Log($"Length:    {PipeLength:F2} mm");

        double correctedLength;
        if (_isCylindrical)
        {
           AppLogger.Log($"Diameter:  {PipeDiameter:F2} mm");
            correctedLength = _isOpen ? PipeLength - 2 * PipeDiameter : PipeLength - PipeDiameter;
        }
        else
        {
           AppLogger.Log($"Width:     {WidthRectangular:F2} mm");
           AppLogger.Log($"Depth:     {DepthRectangular:F2} mm");
            correctedLength = _isOpen ? PipeLength - 2 * DepthRectangular : PipeLength - DepthRectangular;
        }

       AppLogger.Log($"Corrected Length: {correctedLength:F2} mm");
       AppLogger.Log($"Mouth Width:      {MouthWidth:F2} mm");
       AppLogger.Log($"Mouth Height:     {MouthHeight:F2} mm");
       AppLogger.Log($"Windsheet:        {Windsheet:F4} mm");
       AppLogger.Log($"Airflow:          {Airflow:F2} mm³/sec\n");
    }

    public int CalculateMidiNumber()
        => (int)Math.Round(69 + 12 * Math.Log2(Frequency / 440.0));
}
