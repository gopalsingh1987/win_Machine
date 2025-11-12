using System;
using System.Data;
using System.IO;

public class DataLog
{
	private string _strPrefix = "";

	public string strPrefix
	{
		get
		{
			return this._strPrefix;
		}
		set
		{
			this._strPrefix = value;
		}
	}

	public void GeneralLog(string exp)
	{
		try
		{
			if (Util.getApp("CreateLog") == "1")
			{
				exp = DateTime.Now.ToString().PadRight(25, ' ') + exp;
				if (!Directory.Exists(AppDomain.CurrentDomain.BaseDirectory + "/DataLog"))
				{
					Directory.CreateDirectory(AppDomain.CurrentDomain.BaseDirectory + "/DataLog");
				}
				string path = string.Concat(new string[]
				{
					AppDomain.CurrentDomain.BaseDirectory,
					"/DataLog/",
					DateTime.Now.ToString("yyyyMMdd"),
					"_",
					this._strPrefix,
					".txt"
				});
				if (File.Exists(path))
				{
					StreamWriter streamWriter = File.AppendText(path);
					streamWriter.WriteLine(exp);
					streamWriter.Close();
					streamWriter.Dispose();
				}
				else
				{
					FileStream fileStream = File.Create(path);
					StreamWriter streamWriter = new StreamWriter(fileStream);
					streamWriter.WriteLine(exp);
					streamWriter.Close();
					streamWriter.Dispose();
					fileStream.Close();
				}
			}
		}
		catch (Exception)
		{
		}
	}

	public void Write_ResultLog(DataTable dt)
	{
		try
		{
			if (!Directory.Exists(AppDomain.CurrentDomain.BaseDirectory + "/Result"))
			{
				Directory.CreateDirectory(AppDomain.CurrentDomain.BaseDirectory + "/Result");
			}
			string path = string.Concat(new string[]
			{
				AppDomain.CurrentDomain.BaseDirectory,
				"/Result/",
				DateTime.Now.ToString("yyyyMMdd"),
				"_",
				this._strPrefix,
				".txt"
			});
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			if (dt.Rows.Count != 0)
			{
				foreach (DataRow dataRow in dt.Rows)
				{
					string text = "";
					foreach (DataColumn dataColumn in dt.Columns)
					{
						text = ((!(text == "")) ? string.Concat(new string[]
						{
							text,
							",",
							dataColumn.ColumnName,
							":",
							dataRow[dataColumn].ToString()
						}) : (dataColumn.ColumnName + ":" + dataRow[dataColumn].ToString()));
					}
					if (File.Exists(path))
					{
						StreamWriter streamWriter = File.AppendText(path);
						streamWriter.WriteLine(text);
						streamWriter.Close();
						streamWriter.Dispose();
					}
					else
					{
						FileStream fileStream = File.Create(path);
						StreamWriter streamWriter = new StreamWriter(fileStream);
						streamWriter.WriteLine(text);
						streamWriter.Close();
						streamWriter.Dispose();
						fileStream.Close();
					}
				}
			}
		}
		catch (Exception)
		{
		}
	}

	public DataTable Read_ResultLog(DataTable dt)
	{
		try
		{
			if (!Directory.Exists(AppDomain.CurrentDomain.BaseDirectory + "/Result"))
			{
				Directory.CreateDirectory(AppDomain.CurrentDomain.BaseDirectory + "/Result");
			}
			string path = string.Concat(new string[]
			{
				AppDomain.CurrentDomain.BaseDirectory,
				"/Result/",
				DateTime.Now.ToString("yyyyMMdd"),
				"_",
				this._strPrefix,
				".txt"
			});
			if (File.Exists(path))
			{
				string[] array = File.ReadAllLines(path);
				for (int i = 0; i < array.Length; i++)
				{
					if (array[i].Trim() != "")
					{
						string[] array2 = array[i].Split(new char[]
						{
							','
						});
						DataRow dataRow = dt.NewRow();
						for (int j = 0; j < array2.Length; j++)
						{
							dataRow[array2[j].Split(new char[]
							{
								':'
							})[0]] = array2[j].Split(new char[]
							{
								':'
							})[1];
						}
						dt.Rows.Add(dataRow);
						dt.AcceptChanges();
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return dt;
	}

	public void Sync_Log(DataRow dr)
	{
		try
		{
			if (!Directory.Exists(AppDomain.CurrentDomain.BaseDirectory + "/Result"))
			{
				Directory.CreateDirectory(AppDomain.CurrentDomain.BaseDirectory + "/Result");
			}
			string path = string.Concat(new string[]
			{
				AppDomain.CurrentDomain.BaseDirectory,
				"/Result/",
				DateTime.Now.ToString("yyyyMMdd"),
				"_Synced",
				this._strPrefix,
				".txt"
			});
			string text = "";
			foreach (DataColumn dataColumn in dr.Table.Columns)
			{
				text = ((!(text == "")) ? string.Concat(new string[]
				{
					text,
					",",
					dataColumn.ColumnName,
					":",
					dr[dataColumn].ToString()
				}) : (dataColumn.ColumnName + ":" + dr[dataColumn].ToString()));
			}
			if (File.Exists(path))
			{
				StreamWriter streamWriter = File.AppendText(path);
				streamWriter.WriteLine(text);
				streamWriter.Close();
				streamWriter.Dispose();
			}
			else
			{
				FileStream fileStream = File.Create(path);
				StreamWriter streamWriter = new StreamWriter(fileStream);
				streamWriter.WriteLine(text);
				streamWriter.Close();
				streamWriter.Dispose();
				fileStream.Close();
			}
		}
		catch (Exception)
		{
		}
	}

	public DataTable Read_KX21Log(DataTable dt)
	{
		try
		{
			if (!Directory.Exists(AppDomain.CurrentDomain.BaseDirectory + "/Result"))
			{
				Directory.CreateDirectory(AppDomain.CurrentDomain.BaseDirectory + "/Result");
			}
			string path = AppDomain.CurrentDomain.BaseDirectory + "WBC_params.txt";
			if (File.Exists(path))
			{
				string[] array = File.ReadAllLines(path);
				for (int i = 0; i < array.Length; i++)
				{
					if (array[i].Trim() != "")
					{
						string[] array2 = array[i].Split(new char[]
						{
							','
						});
						DataRow dataRow = dt.NewRow();
						for (int j = 0; j < array2.Length; j++)
						{
							dataRow[array2[j].Split(new char[]
							{
								':'
							})[0]] = array2[j].Split(new char[]
							{
								':'
							})[1];
						}
						dt.Rows.Add(dataRow);
						dt.AcceptChanges();
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return dt;
	}
}
