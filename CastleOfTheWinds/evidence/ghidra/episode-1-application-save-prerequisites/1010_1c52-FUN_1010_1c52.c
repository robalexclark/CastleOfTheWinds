// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:1c52; signature and types are provisional.
// Calls: [FUN_1010_117d, KERNEL::DOS3CALL, FUN_1010_21c1]
// Callers: [FUN_1010_01fa, FUN_1010_11d2]

/* WARNING: Removing unreachable block (ram,0x10101dba) */
/* WARNING: Removing unreachable block (ram,0x10101dae) */

void FUN_1010_1c52(undefined2 param_1,uint param_2,undefined2 param_3,int param_4)

{
  char *pcVar1;
  char cVar2;
  code *pcVar3;
  uint uVar4;
  undefined2 uVar5;
  undefined1 extraout_AH;
  undefined1 extraout_AH_00;
  int iVar6;
  undefined1 extraout_AH_01;
  undefined1 extraout_AH_02;
  int iVar8;
  uint extraout_DX;
  uint extraout_DX_00;
  int unaff_BP;
  char *pcVar9;
  undefined2 unaff_DI;
  char *pcVar10;
  undefined2 unaff_SS;
  undefined2 uVar11;
  undefined1 uVar12;
  undefined1 uVar13;
  undefined4 uVar14;
  char cVar7;
  
  uVar11 = 0x10f8;
  uVar4 = DAT_10f8_08a6;
  if ((DAT_10f8_0966 != 0) && (uVar4 = DAT_10f8_08aa, param_2 < 3)) {
    param_2 = DAT_10f8_08a6;
  }
  if (((param_2 < uVar4) && (param_4 != 0)) && ((*(byte *)(param_2 + 0x8ac) & 2) == 0)) {
    uVar12 = param_2 < DAT_10f8_08a6;
    if ((bool)uVar12) {
      uVar12 = 0;
      if ((DAT_1010_0010 & 1) == 0) {
        pcVar3 = (code *)swi(0x21);
        uVar14 = (*pcVar3)(0x10f8,unaff_BP + 1);
      }
      else {
        uVar14 = DOS3CALL(0x1010);
      }
    }
    else {
      uVar14 = FUN_1010_21c1();
    }
    pcVar10 = (char *)((ulong)uVar14 >> 0x10);
    if (((!(bool)uVar12) && ((*(byte *)(param_2 + 0x8ac) & 0x80) != 0)) &&
       (*(byte *)(param_2 + 0x8ac) = *(byte *)(param_2 + 0x8ac) & 0xfb, (int)uVar14 != 0)) {
      uVar5 = 0xd00;
      if (*pcVar10 == '\n') {
        *(byte *)(param_2 + 0x8ac) = *(byte *)(param_2 + 0x8ac) | 4;
      }
      do {
        pcVar9 = (char *)((ulong)uVar14 >> 0x10);
        iVar8 = (int)uVar14;
        pcVar1 = pcVar9 + 1;
        cVar2 = *pcVar9;
        cVar7 = (char)((uint)uVar5 >> 8);
        uVar5 = CONCAT11(cVar7,cVar2);
        if (cVar2 == cVar7) {
          if (iVar8 == 1) {
            if ((*(byte *)(param_2 + 0x8ac) & 0x40) == 0) {
              uVar12 = 0;
              if ((DAT_1010_0010 & 1) == 0) {
                pcVar3 = (code *)swi(0x21);
                iVar6 = (*pcVar3)();
                uVar11 = unaff_DI;
              }
              else {
                uVar11 = 0x1010;
                iVar6 = DOS3CALL();
              }
              uVar13 = true;
              unaff_DI = uVar11;
              if (!(bool)uVar12) {
                uVar12 = 0;
                if (iVar6 != 0) {
                  if ((DAT_1010_0010 & 1) == 0) {
                    pcVar3 = (code *)swi(0x21);
                    (*pcVar3)();
                    uVar12 = extraout_AH_02;
                  }
                  else {
                    unaff_DI = 0x1010;
                    DOS3CALL();
                    uVar12 = extraout_AH_01;
                  }
                  iVar8 = 1;
                }
                uVar5 = CONCAT11(uVar12,0xd);
                goto LAB_1010_1cee;
              }
LAB_1010_1d52:
              uVar12 = (undefined1)((uint)iVar6 >> 8);
              if ((bool)uVar13) break;
            }
            else {
              uVar13 = param_2 < *(uint *)&DAT_10f8_08a6;
              if (!(bool)uVar13) {
LAB_1010_1d30:
                if ((bool)uVar13) {
                  uVar13 = 0;
                  if ((DAT_1010_0010 & 1) == 0) {
                    pcVar3 = (code *)swi(0x21);
                    uVar11 = unaff_SS;
                    iVar6 = (*pcVar3)();
                  }
                  else {
                    uVar5 = 0x1010;
                    iVar6 = DOS3CALL(0x1010,uVar11);
                    uVar11 = uVar5;
                  }
                }
                else {
                  uVar11 = 0x1d3b;
                  iVar6 = FUN_1010_21c1();
                }
                goto LAB_1010_1d52;
              }
              if ((DAT_1010_0010 & 1) == 0) {
                pcVar3 = (code *)swi(0x21);
                (*pcVar3)();
                uVar4 = extraout_DX_00;
                uVar12 = extraout_AH_00;
              }
              else {
                DOS3CALL(0x1010);
                uVar4 = extraout_DX;
                uVar12 = extraout_AH;
              }
              uVar13 = false;
              if ((uVar4 & 0x20) == 0) goto LAB_1010_1d30;
            }
            uVar5 = CONCAT11(uVar12,10);
            goto LAB_1010_1cee;
          }
          if (*pcVar1 != '\n') goto LAB_1010_1cee;
        }
        else {
          if (cVar2 == '\x1a') {
            *(byte *)(param_2 + 0x8ac) = *(byte *)(param_2 + 0x8ac) | 2;
            break;
          }
LAB_1010_1cee:
          *pcVar10 = (char)uVar5;
          pcVar10 = pcVar10 + 1;
        }
        uVar14 = CONCAT22(pcVar1,iVar8 + -1);
      } while (iVar8 + -1 != 0);
    }
  }
  FUN_1010_117d();
  return;
}


