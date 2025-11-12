using System;

public class HL7_Parser
{
	private string _HL7_Message;

	public string HL7_Message
	{
		get
		{
			return this._HL7_Message;
		}
		set
		{
			this._HL7_Message = value;
		}
	}

	public HL7_Parser(string _msg)
	{
		_msg = _msg.Replace("\n", "").Replace("\0", "");
		string[] array = _msg.Split(new char[]
		{
			'\r'
		});
		_msg = "";
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Length > 4)
			{
				_msg = _msg + array[i] + "\r";
			}
		}
		this.HL7_Message = _msg;
	}

	public void setMessageSegment(string _Segment, int _index, string _value)
	{
		string[] array = this.HL7_Message.Split(new char[]
		{
			'\r'
		});
		this.HL7_Message = "";
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].StartsWith(_Segment))
			{
				string[] array2 = array[i].Split(new char[]
				{
					'|'
				});
				array[i] = "";
				for (int j = 0; j < array2.Length; j++)
				{
					if (j == _index)
					{
						array2[j] = _value;
					}
					if (j == 0)
					{
						array[i] = array2[j];
					}
					else
					{
						array[i] = array[i] + "|" + array2[j];
					}
				}
			}
			this.HL7_Message = array[i] + "\r";
		}
	}

	public string getMessageSegment(string _Segment, int _index)
	{
		string[] array = this.HL7_Message.Split(new char[]
		{
			'\r'
		});
		string result;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].StartsWith(_Segment))
			{
				string[] array2 = array[i].Split(new char[]
				{
					'|'
				});
				for (int j = 0; j < array2.Length; j++)
				{
					if (j == _index)
					{
						result = array2[j];
						return result;
					}
				}
			}
		}
		result = "";
		return result;
	}

	public string getMessageSegment1(string _Segment, int _index)
	{
		this.HL7_Message = this.HL7_Message.Substring(74).Trim();
		string[] array = this.HL7_Message.Split(new char[]
		{
			'\r'
		});
		string result;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].StartsWith(_Segment))
			{
				string[] array2 = array[i].Split(new char[]
				{
					'|'
				});
				for (int j = 0; j < array2.Length; j++)
				{
					if (j == _index)
					{
						result = array2[j];
						return result;
					}
				}
			}
		}
		result = "";
		return result;
	}
}
