using System;
using System.Data;
using System.IO.Ports;
using System.Windows.Forms;

public static class GlobalData
{
	public enum TransmissionType
	{
		Text,
		Hex
	}

	public enum MessageType
	{
		Incoming,
		Outgoing,
		Normal,
		Warning,
		Error
	}

	private static string _baudRate = string.Empty;

	private static string _parity = string.Empty;

	private static string _stopBits = string.Empty;

	private static string _dataBits = string.Empty;

	private static string _portName = string.Empty;

	private static GlobalData.TransmissionType _transType;

	private static string _CurrentComm = string.Empty;

	private static bool _DtrEnable = false;

	public static SerialPort comPort = new SerialPort();

	private static TextBox _txtInputSignal;

	private static TextBox _txtAsciiData;

	private static string _ComStatus;

	public static string ComStatus
	{
		get
		{
			return GlobalData._ComStatus;
		}
		set
		{
			GlobalData._ComStatus = value;
		}
	}

	public static bool DtrEnable
	{
		get
		{
			return GlobalData._DtrEnable;
		}
		set
		{
			GlobalData._DtrEnable = value;
		}
	}

	public static string BaudRate
	{
		get
		{
			return GlobalData._baudRate;
		}
		set
		{
			GlobalData._baudRate = value;
		}
	}

	public static string Parity
	{
		get
		{
			return GlobalData._parity;
		}
		set
		{
			GlobalData._parity = value;
		}
	}

	public static string StopBits
	{
		get
		{
			return GlobalData._stopBits;
		}
		set
		{
			GlobalData._stopBits = value;
		}
	}

	public static string DataBits
	{
		get
		{
			return GlobalData._dataBits;
		}
		set
		{
			GlobalData._dataBits = value;
		}
	}

	public static string PortName
	{
		get
		{
			return GlobalData._portName;
		}
		set
		{
			GlobalData._portName = value;
		}
	}

	public static GlobalData.TransmissionType CurrentTransmissionType
	{
		get
		{
			return GlobalData._transType;
		}
		set
		{
			GlobalData._transType = value;
		}
	}

	public static TextBox txtInputSignal
	{
		get
		{
			return GlobalData._txtInputSignal;
		}
		set
		{
			GlobalData._txtInputSignal = value;
		}
	}

	public static TextBox txtAsciiData
	{
		get
		{
			return GlobalData._txtAsciiData;
		}
		set
		{
			GlobalData._txtAsciiData = value;
		}
	}

	public static bool OpenPort()
	{
		bool result;
		try
		{
			if (GlobalData.comPort.IsOpen)
			{
				GlobalData.comPort.Close();
			}
			GlobalData.comPort.BaudRate = Util.GetInt(Util.getApp("BaudRate"));
			GlobalData.comPort.DataBits = Util.GetInt(Util.getApp("DataBit"));
			GlobalData.comPort.StopBits = (StopBits)Enum.Parse(typeof(StopBits), Util.getApp("StopBit"));
			GlobalData.comPort.Parity = (Parity)Enum.Parse(typeof(Parity), Util.getApp("Parity"));
			GlobalData.comPort.PortName = Util.getApp("PortName");
			if (GlobalData._DtrEnable)
			{
				GlobalData.comPort.DtrEnable = true;
				GlobalData.comPort.RtsEnable = true;
			}
			GlobalData._ComStatus = string.Concat(new string[]
			{
				GlobalData.comPort.PortName,
				",",
				GlobalData.comPort.BaudRate.ToString(),
				",",
				GlobalData.comPort.DataBits.ToString(),
				",",
				Util.getApp("StopBit"),
				",",
				Util.getApp("Parity")
			});
			GlobalData.comPort.Open();
			GlobalData._ComStatus += ",Open";
			result = true;
		}
		catch (Exception var_0_188)
		{
			GlobalData._ComStatus += ",Close";
			result = false;
		}
		return result;
	}

	public static DataTable getOrder(string RequestCode)
	{
		string text = Util.DecryptData(Util.getApp("Machine"));
		return Util.getDT(string.Concat(new string[]
		{
			"CALL select_MachineOrder('",
			text,
			"','",
			RequestCode,
			"','') "
		}));
	}

	[STAThread]
	public static void DisplayData(string msg)
	{
		if (GlobalData._txtInputSignal != null)
		{
			GlobalData._txtInputSignal.Invoke(new EventHandler(delegate(object param0, EventArgs param1)
			{
				if (GlobalData._txtInputSignal.Lines.Length > 500)
				{
					GlobalData._txtInputSignal.Text = "";
				}
				GlobalData._txtInputSignal.AppendText(msg + "\r\n");
				GlobalData._txtInputSignal.ScrollToCaret();
			}));
		}
		DataLog dataLog = new DataLog
		{
			strPrefix = "in"
		};
		dataLog.GeneralLog(msg);
	}

	[STAThread]
	public static void DisplayDataReading(string msg)
	{
		if (GlobalData._txtAsciiData != null)
		{
			GlobalData._txtAsciiData.Invoke(new EventHandler(delegate(object param0, EventArgs param1)
			{
				if (GlobalData._txtAsciiData.Lines.Length > 500)
				{
					GlobalData._txtAsciiData.Text = "";
				}
				GlobalData._txtAsciiData.AppendText(msg + "\r\n");
				GlobalData._txtAsciiData.ScrollToCaret();
			}));
		}
		DataLog dataLog = new DataLog
		{
			strPrefix = "out"
		};
		dataLog.GeneralLog(msg);
	}
}
