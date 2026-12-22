using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using ThoughtWorks.QRCode.Codec;

namespace NAVIUSXMLGeneratorServiceCR
{
	internal class CodigoQR
	{
		public byte[] GeneraCodigoQR(string TextoCodificar)
		{
			try
			{
				QRCodeEncoder CodigoQR = new QRCodeEncoder();
				CodigoQR.QRCodeEncodeMode = QRCodeEncoder.ENCODE_MODE.BYTE;
				CodigoQR.QRCodeScale = 4;
				CodigoQR.QRCodeErrorCorrect = QRCodeEncoder.ERROR_CORRECTION.M;
				CodigoQR.QRCodeVersion = 0;
				CodigoQR.QRCodeBackgroundColor = Color.White;
				CodigoQR.QRCodeForegroundColor = Color.Black;
				return imageToByteArray(CodigoQR.Encode(TextoCodificar, Encoding.UTF8));
			}
			catch (Exception)
			{
				throw;
			}
		}

		public byte[] imageToByteArray(Image imageIn)
		{
			try
			{
				MemoryStream ms = new MemoryStream();
				imageIn.Save(ms, ImageFormat.Png);
				return ms.ToArray();
			}
			catch (Exception)
			{
				throw;
			}
		}
	}
}
