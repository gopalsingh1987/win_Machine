using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Data;

public class Filewrite
{
    private string _strPrefix1 = "";

    public string strPrefix1
    {
        set { _strPrefix1 = value; }
        get { return _strPrefix1; }
    }


    public void GeneralLog(string exp)
    {
        try
        {

            if (Util.getApp("CreateLog") == "1")
            {
               
                FileStream fs;
                StreamWriter sw;
                string fname = Util.getApp("XmlFile") + "/" + _strPrefix1 + ".xml";
                if (System.IO.File.Exists(fname))
                {
                    sw = File.AppendText(fname);
                    sw.WriteLine(exp);
                    sw.Close();
                    sw.Dispose();
                }
                else
                {
                    fs = File.Create(fname);
                    sw = new StreamWriter(fs);
                    sw.WriteLine(exp);
                    sw.Close();
                    sw.Dispose();
                    fs.Close();
                }
            }
        }
        catch (Exception ex)
        {
            DataLog aa = new DataLog();
            aa.strPrefix = "XmlFiledata";
            aa.GeneralLog(ex.ToString());

        }
    }
}

